using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace StardewLivingRPG.Integrations;

public sealed class OpenRouterClient
{
	private const int MaxAttempts = 3;

	private const int RequestTimeoutSeconds = 60;

	private const int RateLimitWindowSeconds = 60;

	private const int MaxRateLimitWaitSeconds = 65;

	private const int DefaultMaxRequestsPerMinute = 20;

	private const string AppTitleHeader = "X-Title";

	private const string AppTitleValue = "Stardew Living RPG";

	internal const string DailyQuotaMarker = "free-models-per-day";

	private static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(1.0);

	private static readonly TimeSpan SecondRetryDelay = TimeSpan.FromSeconds(3.0);

	private readonly HttpClient _http;

	private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = true
	};

	private readonly string _apiBaseUrl;

	private readonly string _apiKey;

	private readonly string _model;

	private readonly int _maxRequestsPerMinute;

	private readonly bool _allowLoopback;

	private readonly object _rateWindowLock = new object();

	private readonly Queue<DateTime> _rateWindow = new Queue<DateTime>();

	private const double LocalSlowReplySeconds = 20.0;

	private static readonly Regex SafetyVerdictLinePattern = new Regex("^(?:(?:(?:user|response|prompt|agent|assistant)\\s+)?safety\\s*:\\s*)?(?:safe|unsafe)(?:\\s*[,:]?\\s*s\\d+(?:\\s*,\\s*s\\d+)*)?\\s*[.!]?$|^s\\d+(?:\\s*,\\s*s\\d+)*$", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	public bool IsConfigured
	{
		get
		{
			Uri result;
			return Uri.TryCreate(_apiBaseUrl, UriKind.Absolute, out result) && (_allowLoopback ? IsLoopbackHttpEndpoint(result) : (!string.IsNullOrWhiteSpace(_apiKey) && IsValidPublicHttpEndpoint(result)));
		}
	}

	public Action? OnChatCompletionDispatched { get; set; }

	public Action<double>? OnLocalServerTooSlow { get; set; }

	public OpenRouterClient(string apiBaseUrl, string apiKey, string model, int maxRequestsPerMinute, bool allowLoopback = false)
	{
		_apiBaseUrl = apiBaseUrl ?? throw new ArgumentNullException("apiBaseUrl");
		_apiKey = apiKey ?? string.Empty;
		_model = (string.IsNullOrWhiteSpace(model) ? "openrouter/free" : model.Trim());
		_maxRequestsPerMinute = ((maxRequestsPerMinute > 0) ? maxRequestsPerMinute : 20);
		_allowLoopback = allowLoopback;
		_http = new HttpClient();
		if (!string.IsNullOrWhiteSpace(_apiKey))
		{
			_http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
		}
		_http.DefaultRequestHeaders.Add("X-Title", "Stardew Living RPG");
		EnsureEndpointIsSafe();
	}

	public async Task<string?> ChatCompletionAsync(IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct, int? maxAttempts = null)
	{
		EnsureUsableForChatRequest(messages);
		EnsureEndpointIsSafe();
		return await SendChatCompletionAsync(BuildChatPayload(messages, includeResponseFormat: false), null, ct, maxAttempts);
	}

	public async Task<string?> ChatCompletionStructuredAsync(IReadOnlyList<(string Role, string Content)> messages, CancellationToken ct, int? maxAttempts = null)
	{
		EnsureUsableForChatRequest(messages);
		EnsureEndpointIsSafe();
		return await SendChatCompletionAsync(BuildChatPayload(messages, includeResponseFormat: true), BuildChatPayload(messages, includeResponseFormat: false), ct, maxAttempts);
	}

	private static void EnsureUsableForChatRequest(IReadOnlyList<(string Role, string Content)> messages)
	{
		ArgumentNullException.ThrowIfNull(messages, "messages");
		if (messages.Count == 0)
		{
			throw new ArgumentException("At least one message is required.", "messages");
		}
	}

	private string BuildChatPayload(IReadOnlyList<(string Role, string Content)> messages, bool includeResponseFormat)
	{
		var messages2 = messages.Select(((string Role, string Content) m) => new
		{
			role = m.Role,
			content = m.Content
		}).ToArray();
		object value = (includeResponseFormat ? ((object)new
		{
			model = _model,
			messages = messages2,
			response_format = new
			{
				type = "json_schema",
				json_schema = new
				{
					name = "npc_reply",
					strict = false,
					schema = new
					{
						type = "object",
						properties = new
						{
							message = new
							{
								type = "string"
							},
							emotion = new
							{
								type = new string[2] { "string", "null" }
							},
							commands = new
							{
								type = "array",
								items = new
								{
									type = "object",
									properties = new
									{
										command = new
										{
											type = "string"
										},
										arguments = new
										{
											type = "object"
										}
									},
									required = new string[1] { "command" }
								}
							}
						},
						required = new string[2] { "message", "commands" },
						additionalProperties = false
					}
				}
			}
		}) : ((object)new
		{
			model = _model,
			messages = messages2
		}));
		return JsonSerializer.Serialize(value, _jsonOptions);
	}

	private async Task<string?> SendChatCompletionAsync(string payload, string? fallbackPayload, CancellationToken ct, int? maxAttemptsOverride)
	{
		OnChatCompletionDispatched?.Invoke();
		string url = _apiBaseUrl.TrimEnd('/') + "/chat/completions";
		string payloadInUse = payload;
		bool fallbackAvailable = fallbackPayload != null;
		int maxAttempts = Math.Max(1, maxAttemptsOverride ?? 3);
		OpenRouterHttpException failure = null;
		int attemptsMade = 0;
		for (int attempt = 0; attempt < maxAttempts; attempt++)
		{
			ct.ThrowIfCancellationRequested();
			await AcquireRateLimitSlotAsync(ct);
			attemptsMade = attempt + 1;
			Stopwatch attemptTimer = Stopwatch.StartNew();
			try
			{
				using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
				timeoutCts.CancelAfter(TimeSpan.FromSeconds(60.0));
				using HttpRequestMessage msg = new HttpRequestMessage(HttpMethod.Post, url)
				{
					Content = new StringContent(payloadInUse, Encoding.UTF8, "application/json")
				};
				using HttpResponseMessage res = await _http.SendAsync(msg, timeoutCts.Token);
				string body = await res.Content.ReadAsStringAsync(timeoutCts.Token);
				if (res.IsSuccessStatusCode)
				{
					string content = TryExtractChatContent(body);
					if (!IsSafetyClassifierVerdict(content))
					{
						return content;
					}
					failure = new OpenRouterHttpException("OpenRouter returned a safety-classifier verdict instead of a reply: " + TrimForLog(content));
					if (attempt != maxAttempts - 1)
					{
						await Task.Delay((attempt == 0) ? FirstRetryDelay : SecondRetryDelay, ct);
						continue;
					}
					break;
				}
				string detail = BuildHttpErrorDetail(res.StatusCode, body);
				if (res.StatusCode != HttpStatusCode.TooManyRequests && res.StatusCode < HttpStatusCode.InternalServerError)
				{
					if (fallbackAvailable && res.StatusCode == HttpStatusCode.BadRequest)
					{
						fallbackAvailable = false;
						payloadInUse = fallbackPayload;
						failure = null;
						continue;
					}
					throw new OpenRouterHttpException(detail, (int)res.StatusCode, TryExtractApiErrorMessage(body) ?? TrimForLog(body));
				}
				int? retryAfterSeconds = TryReadRetryAfterSeconds(res);
				if (res.StatusCode == HttpStatusCode.TooManyRequests && detail.Contains("free-models-per-day", StringComparison.OrdinalIgnoreCase))
				{
					throw new OpenRouterHttpException(detail, (int)res.StatusCode, TryExtractApiErrorMessage(body) ?? TrimForLog(body));
				}
				failure = new OpenRouterHttpException(detail, (int)res.StatusCode, TryExtractApiErrorMessage(body) ?? TrimForLog(body), retryAfterSeconds);
				if (attempt == maxAttempts - 1)
				{
					break;
				}
				TimeSpan backoff = ((attempt == 0) ? FirstRetryDelay : SecondRetryDelay);
				if (retryAfterSeconds.HasValue && retryAfterSeconds.GetValueOrDefault() > 0)
				{
					backoff = TimeSpan.FromSeconds(Math.Min(retryAfterSeconds.Value, 65));
				}
				await Task.Delay(backoff, ct);
				continue;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				ReportIfLocalServerTooSlow(attemptTimer.Elapsed.TotalSeconds);
				throw;
			}
			catch (Exception ex2) when (!(ex2 is InvalidOperationException))
			{
				failure = new OpenRouterHttpException("OpenRouter chat completion failed: " + ex2.Message, null, "", null, ex2);
				if (_allowLoopback && ex2 is OperationCanceledException)
				{
					ReportIfLocalServerTooSlow(attemptTimer.Elapsed.TotalSeconds);
					break;
				}
				goto IL_080b;
			}
			IL_080b:
			if (failure == null || attempt == maxAttempts - 1)
			{
				break;
			}
			await Task.Delay((attempt == 0) ? FirstRetryDelay : SecondRetryDelay, ct);
		}
		if (failure == null)
		{
			throw new OpenRouterHttpException("OpenRouter chat completion failed: unknown error");
		}
		if (IsTimeoutFailure(failure))
		{
			throw new OpenRouterHttpException($"OpenRouter chat completion timed out after {60}s per attempt across {attemptsMade} attempt(s): {failure.Message}");
		}
		throw new OpenRouterHttpException($"OpenRouter chat completion failed after {attemptsMade} attempt(s): {failure.Message}", failure.StatusCode, failure.BodyExcerpt, failure.RetryAfterSeconds);
	}

	internal static bool IsSafetyClassifierVerdict(string? content)
	{
		if (string.IsNullOrWhiteSpace(content))
		{
			return false;
		}
		List<string> list = (from line in content.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
			select line.Trim() into line
			where line.Length > 0
			select line).ToList();
		return list.Count > 0 && list.All((string line) => SafetyVerdictLinePattern.IsMatch(line));
	}

	private void ReportIfLocalServerTooSlow(double waitedSeconds)
	{
		if (_allowLoopback && waitedSeconds >= 20.0)
		{
			OnLocalServerTooSlow?.Invoke(waitedSeconds);
		}
	}

	private static bool IsTimeoutFailure(OpenRouterHttpException failure)
	{
		return failure.InnerException is OperationCanceledException || failure.Message.Contains("canceled", StringComparison.OrdinalIgnoreCase) || failure.Message.Contains("cancelled", StringComparison.OrdinalIgnoreCase);
	}

	private static int? TryReadRetryAfterSeconds(HttpResponseMessage response)
	{
		RetryConditionHeaderValue retryAfter = response.Headers.RetryAfter;
		if (retryAfter == null)
		{
			return null;
		}
		TimeSpan? delta = retryAfter.Delta;
		if (delta.HasValue)
		{
			TimeSpan valueOrDefault = delta.GetValueOrDefault();
			if (true)
			{
				return Math.Max(0, (int)Math.Ceiling(valueOrDefault.TotalSeconds));
			}
		}
		DateTimeOffset? date = retryAfter.Date;
		if (date.HasValue)
		{
			DateTimeOffset valueOrDefault2 = date.GetValueOrDefault();
			if (true)
			{
				int val = (int)Math.Ceiling((valueOrDefault2.DateTime - DateTime.UtcNow).TotalSeconds);
				return Math.Max(0, val);
			}
		}
		return null;
	}

	public async Task<List<OpenRouterModelInfo>> GetModelsAsync(CancellationToken ct)
	{
		EnsureEndpointIsSafe();
		string url = _apiBaseUrl.TrimEnd('/') + "/models";
		using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeoutCts.CancelAfter(TimeSpan.FromSeconds(30.0));
		await AcquireRateLimitSlotAsync(timeoutCts.Token);
		using HttpResponseMessage res = await _http.GetAsync(url, timeoutCts.Token);
		string body = await res.Content.ReadAsStringAsync(timeoutCts.Token);
		if (!res.IsSuccessStatusCode)
		{
			throw new InvalidOperationException($"OpenRouter model catalog request failed: HTTP {(int)res.StatusCode}. {TryExtractApiErrorMessage(body) ?? TrimForLog(body)}");
		}
		return ParseModelCatalog(body);
	}

	private static List<OpenRouterModelInfo> ParseModelCatalog(string body)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(body);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.ValueKind != JsonValueKind.Object || !rootElement.TryGetProperty("data", out var value) || value.ValueKind != JsonValueKind.Array)
		{
			throw new InvalidOperationException("OpenRouter model catalog response had an unexpected shape.");
		}
		List<OpenRouterModelInfo> list = new List<OpenRouterModelInfo>();
		foreach (JsonElement item in value.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("id", out var value2) || value2.ValueKind != JsonValueKind.String)
			{
				continue;
			}
			string text = value2.GetString() ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(text))
			{
				string text2 = ((item.TryGetProperty("name", out var value3) && value3.ValueKind == JsonValueKind.String) ? value3.GetString() : null);
				if (string.IsNullOrWhiteSpace(text2))
				{
					text2 = text;
				}
				long contextLength = 0L;
				if (item.TryGetProperty("context_length", out var value4) && value4.ValueKind == JsonValueKind.Number && value4.TryGetInt64(out var value5))
				{
					contextLength = value5;
				}
				string a = ReadPricingString(item, "prompt");
				string a2 = ReadPricingString(item, "completion");
				bool isFree = string.Equals(a, "0", StringComparison.Ordinal) && string.Equals(a2, "0", StringComparison.Ordinal);
				list.Add(new OpenRouterModelInfo(text, text2, contextLength, isFree));
			}
		}
		return list;
	}

	private static string? ReadPricingString(JsonElement modelEntry, string pricingKey)
	{
		if (!modelEntry.TryGetProperty("pricing", out var value) || value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(pricingKey, out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return null;
		}
		return value2.GetString();
	}

	private async Task AcquireRateLimitSlotAsync(CancellationToken ct)
	{
		DateTime waitDeadline = DateTime.UtcNow.AddSeconds(65.0);
		while (true)
		{
			TimeSpan delay;
			lock (_rateWindowLock)
			{
				DateTime now = DateTime.UtcNow;
				while (_rateWindow.Count > 0 && now - _rateWindow.Peek() >= TimeSpan.FromSeconds(60.0))
				{
					_rateWindow.Dequeue();
				}
				if (_rateWindow.Count < _maxRequestsPerMinute)
				{
					_rateWindow.Enqueue(now);
					return;
				}
				delay = _rateWindow.Peek() + TimeSpan.FromSeconds(60.0) - now;
				if (delay <= TimeSpan.Zero)
				{
					delay = TimeSpan.FromMilliseconds(1.0);
				}
			}
			if (DateTime.UtcNow + delay > waitDeadline)
			{
				break;
			}
			await Task.Delay(delay, ct);
			delay = default;
		}
		throw new InvalidOperationException("OpenRouter rate limit wait exceeded");
	}

	public async Task<bool> ValidateKeyAsync(CancellationToken ct)
	{
		EnsureEndpointIsSafe();
		using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeoutCts.CancelAfter(TimeSpan.FromSeconds(20.0));
		using HttpResponseMessage res = await _http.GetAsync(_apiBaseUrl.TrimEnd('/') + "/key", timeoutCts.Token);
		HttpStatusCode statusCode = res.StatusCode;
		if ((statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden) ? true : false)
		{
			return false;
		}
		if (!res.IsSuccessStatusCode)
		{
			throw new InvalidOperationException($"OpenRouter key check failed: HTTP {(int)res.StatusCode}.");
		}
		return true;
	}

	private void EnsureEndpointIsSafe()
	{
		if (Uri.TryCreate(_apiBaseUrl, UriKind.Absolute, out Uri result) && (_allowLoopback ? IsLoopbackHttpEndpoint(result) : IsValidPublicHttpEndpoint(result)))
		{
			return;
		}
		string text = (Uri.TryCreate(_apiBaseUrl, UriKind.Absolute, out Uri result2) ? result2.Host : _apiBaseUrl);
		throw new InvalidOperationException(_allowLoopback ? ("Local LLM endpoint rejected: '" + text + "'. Only this computer (localhost / 127.0.0.1) is allowed.") : ("OpenRouter endpoint rejected for safety: '" + text + "'. Only public http/https endpoints are allowed."));
	}

	public static bool IsLoopbackHttpEndpoint(Uri endpoint)
	{
		if ((object)endpoint == null || !endpoint.IsAbsoluteUri || (!string.Equals(endpoint.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && !string.Equals(endpoint.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
		{
			return false;
		}
		IPAddress address;
		return IPAddress.TryParse(endpoint.Host, out address) ? IPAddress.IsLoopback(address) : string.Equals(endpoint.Host, "localhost", StringComparison.OrdinalIgnoreCase);
	}

	public static bool IsValidPublicHttpEndpoint(Uri endpoint)
	{
		if ((object)endpoint == null || !endpoint.IsAbsoluteUri)
		{
			return false;
		}
		if (!string.Equals(endpoint.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && !string.Equals(endpoint.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string host = endpoint.Host;
		if (string.IsNullOrWhiteSpace(host))
		{
			return false;
		}
		if (IPAddress.TryParse(host, out IPAddress address))
		{
			return IsPublicAddress(address);
		}
		try
		{
			IPAddress[] hostAddresses = Dns.GetHostAddresses(host);
			if (hostAddresses == null || hostAddresses.Length == 0)
			{
				return false;
			}
			return hostAddresses.All(IsPublicAddress);
		}
		catch
		{
			return false;
		}
	}

	private static bool IsPublicAddress(IPAddress address)
	{
		if (address.AddressFamily == AddressFamily.InterNetwork)
		{
			return !IsPrivateOrReservedIpv4(address);
		}
		if (address.AddressFamily == AddressFamily.InterNetworkV6)
		{
			return !IsPrivateOrReservedIpv6(address);
		}
		return false;
	}

	private static bool IsPrivateOrReservedIpv4(IPAddress address)
	{
		byte[] addressBytes = address.GetAddressBytes();
		if (addressBytes.Length != 4)
		{
			return true;
		}
		byte b = addressBytes[0];
		if (b == 0 || b == 10 || b == 127 || b >= 224)
		{
			return true;
		}
		if (b == 169 && addressBytes[1] == 254)
		{
			return true;
		}
		if (b == 172 && addressBytes[1] >= 16 && addressBytes[1] <= 31)
		{
			return true;
		}
		if (b == 192 && addressBytes[1] == 168)
		{
			return true;
		}
		return false;
	}

	private static bool IsPrivateOrReservedIpv6(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
		{
			return IsPrivateOrReservedIpv4(address.MapToIPv4());
		}
		if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal || address.IsIPv6Multicast)
		{
			return true;
		}
		byte[] addressBytes = address.GetAddressBytes();
		if (addressBytes.Length != 16)
		{
			return true;
		}
		if (addressBytes.All((byte b) => b == 0))
		{
			return true;
		}
		if ((addressBytes[0] & 0xFE) == 252)
		{
			return true;
		}
		if (addressBytes[0] == 254 && (addressBytes[1] & 0xC0) == 192)
		{
			return true;
		}
		if (addressBytes[0] == 32 && addressBytes[1] == 1 && addressBytes[2] == 13 && addressBytes[3] == 184)
		{
			return true;
		}
		return false;
	}

	private static string? TryExtractChatContent(string body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (!rootElement.TryGetProperty("choices", out var value) || value.ValueKind != JsonValueKind.Array || value.GetArrayLength() == 0)
			{
				return null;
			}
			JsonElement jsonElement = value[0];
			if (jsonElement.ValueKind != JsonValueKind.Object || !jsonElement.TryGetProperty("message", out var value2) || value2.ValueKind != JsonValueKind.Object || !value2.TryGetProperty("content", out var value3) || value3.ValueKind != JsonValueKind.String)
			{
				return null;
			}
			return value3.GetString();
		}
		catch
		{
			return null;
		}
	}

	private static string BuildHttpErrorDetail(HttpStatusCode statusCode, string body)
	{
		string text = TryExtractApiErrorMessage(body);
		return $"OpenRouter chat completion failed: HTTP {(int)statusCode}. {text ?? TrimForLog(body)}";
	}

	private static string? TryExtractApiErrorMessage(string body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (rootElement.TryGetProperty("error", out var value) && value.ValueKind == JsonValueKind.Object && value.TryGetProperty("message", out var value2) && value2.ValueKind == JsonValueKind.String)
			{
				string text = value2.GetString();
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text.Trim();
				}
			}
			if (rootElement.TryGetProperty("message", out var value3) && value3.ValueKind == JsonValueKind.String)
			{
				string text2 = value3.GetString();
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2.Trim();
				}
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private static string TrimForLog(string? text)
	{
		string text2 = (text ?? string.Empty).Trim();
		if (text2.Length <= 200)
		{
			return text2;
		}
		return text2.Substring(0, 197) + "...";
	}
}
