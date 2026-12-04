using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.Integrations;

public sealed class Player2Client
{
	private sealed class DesktopChatDropDetector : DelegatingHandler
	{
		private readonly Player2Client _owner;

		public DesktopChatDropDetector(Player2Client owner)
			: base(new HttpClientHandler())
		{
			_owner = owner;
		}

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			bool isDesktopChat = _owner.IsDesktopGameScopedChatRequest(request);
			try
			{
				HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
				if (isDesktopChat)
				{
					Interlocked.Exchange(ref _owner._consecutiveDroppedDesktopChats, 0);
				}
				return response;
			}
			catch (HttpRequestException ex) when (isDesktopChat && ex.InnerException is IOException)
			{
				_owner.NoteDesktopChatDropped();
				throw;
			}
		}
	}

	private sealed class WebNpcChatNotFoundResender : DelegatingHandler
	{
		private const int MaxResends = 2;

		private readonly Player2Client _owner;

		public WebNpcChatNotFoundResender(Player2Client owner, HttpMessageHandler innerHandler)
			: base(innerHandler)
		{
			_owner = owner;
		}

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
			if (!IsWebNpcChatRequest(request))
			{
				return response;
			}
			for (int resend = 1; resend <= 2; resend++)
			{
				if (response.StatusCode != HttpStatusCode.NotFound)
				{
					break;
				}
				response.Dispose();
				IMonitor? monitor = _owner._monitor;
				if (monitor != null)
				{
					monitor.Log($"[Player2Client] Web NPC chat got 404; resending on a new connection ({resend}/{2}).", (LogLevel)0);
				}
				response = await base.SendAsync(request, cancellationToken);
			}
			return response;
		}

		private static bool IsWebNpcChatRequest(HttpRequestMessage request)
		{
			Uri requestUri = request.RequestUri;
			return request.Method == HttpMethod.Post && (object)requestUri != null && !requestUri.IsLoopback && requestUri.AbsolutePath.Contains("/npcs/", StringComparison.OrdinalIgnoreCase) && requestUri.AbsolutePath.EndsWith("/chat", StringComparison.OrdinalIgnoreCase);
		}
	}

	private sealed class LoginWebResponse
	{
		public string P2Key { get; set; } = "";
	}

	private sealed class DeviceAuthTokenSuccessResponse
	{
		[JsonPropertyName("p2key")]
		public string P2Key { get; set; } = "";
	}

	private sealed class DeviceAuthStartAttemptResult
	{
		public bool IsSuccessStatusCode { get; set; }

		public HttpStatusCode StatusCode { get; set; }

		public string Body { get; set; } = string.Empty;
	}

	private sealed class DeviceAuthTokenPollAttemptResult
	{
		public bool IsSuccessStatusCode { get; set; }

		public HttpStatusCode StatusCode { get; set; }

		public string Body { get; set; } = string.Empty;

		public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	}

	private sealed class DeviceAuthTokenErrorResponse
	{
		[JsonPropertyName("status")]
		public string? Status { get; set; }

		[JsonPropertyName("error")]
		public string? Error { get; set; }

		[JsonPropertyName("message")]
		public string? Message { get; set; }
	}

	private const int MaxMarketOutlookLineCharacters = 120;

	private const int MaxRewrittenEventTitleCharacters = 80;

	private const int MaxRewrittenEventContentCharacters = 420;

	private readonly HttpClient _http;

	private readonly HttpClient _longPollHttp;

	private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = true
	};

	private string? _apiBaseUrl;

	private string? _p2Key;

	private string? _desktopGameId;

	private const string DesktopSpawnVoiceId = "test";

	private string? _headlineEditorNpcId;

	private readonly HashSet<string> _usedNewspaperReplies = new HashSet<string>(StringComparer.Ordinal);

	private readonly SemaphoreSlim _headlineEditorNpcLock = new SemaphoreSlim(1, 1);

	private string? _magicianFlavorNpcId;

	private readonly SemaphoreSlim _magicianFlavorNpcLock = new SemaphoreSlim(1, 1);

	private readonly Dictionary<string, string> _addonPurposeNpcIdByKey = new Dictionary<string, string>(StringComparer.Ordinal);

	private readonly SemaphoreSlim _addonPurposeNpcLock = new SemaphoreSlim(1, 1);

	private Func<string, DateTime, CancellationToken, Task<string?>>? _scopedReplyWaitHook;

	private const int ScopedReplyWaitSeconds = 45;

	private readonly IMonitor? _monitor;

	private int _consecutiveDroppedDesktopChats;

	private const int DroppedDesktopChatsBeforeWorkerLost = 2;

	public bool IsDesktopGameScopedActive => !string.IsNullOrWhiteSpace(_desktopGameId);

	public event Action? DesktopChatWorkerLost;

	public Player2Client(HttpClient? httpClient = null, IMonitor? monitor = null)
	{
		_http = httpClient ?? new HttpClient(new WebNpcChatNotFoundResender(this, new DesktopChatDropDetector(this)));
		_http.Timeout = TimeSpan.FromSeconds(20.0);
		_http.DefaultRequestHeaders.ConnectionClose = true;
		_longPollHttp = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(70.0)
		};
		_longPollHttp.DefaultRequestHeaders.ConnectionClose = true;
		_monitor = monitor;
	}

	public void SetGameClientId(string gameClientId)
	{
		HttpClient[] array = new HttpClient[2] { _http, _longPollHttp };
		foreach (HttpClient httpClient in array)
		{
			httpClient.DefaultRequestHeaders.Remove("player2-game-key");
			if (!string.IsNullOrWhiteSpace(gameClientId))
			{
				httpClient.DefaultRequestHeaders.Add("player2-game-key", gameClientId.Trim());
			}
		}
	}

	private static TownProfile ResolveActiveTownProfile()
	{
		GameLocation currentLocation = Game1.currentLocation;
		return TownProfileResolver.ResolveForLocation((currentLocation != null) ? currentLocation.Name : null);
	}

	public void SetCredentials(string apiBaseUrl, string p2Key)
	{
		_apiBaseUrl = apiBaseUrl;
		_p2Key = p2Key;
	}

	public void SetDesktopGameContext(string? gameId)
	{
		_desktopGameId = (string.IsNullOrWhiteSpace(gameId) ? null : gameId);
	}

	public void SetScopedReplyWaitHook(Func<string, DateTime, CancellationToken, Task<string?>>? hook)
	{
		_scopedReplyWaitHook = hook;
	}

	private string BuildNpcUrl(string apiBaseUrl, string relativePath)
	{
		string text = apiBaseUrl.TrimEnd('/');
		if (!string.IsNullOrWhiteSpace(_desktopGameId) && Uri.TryCreate(text, UriKind.Absolute, out Uri result) && (result.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || result.Host.Equals("127.0.0.1", StringComparison.Ordinal)))
		{
			return $"{text}/npc/games/{_desktopGameId}/{relativePath}";
		}
		return text + "/" + relativePath;
	}

	public async Task<string> LoginViaLocalAppAsync(string localAuthBaseUrl, string gameClientId, CancellationToken ct)
	{
		string url = localAuthBaseUrl.TrimEnd('/') + "/login/web/" + Uri.EscapeDataString(gameClientId);
		using HttpResponseMessage res = await _http.PostAsync(url, null, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		res.EnsureSuccessStatusCode();
		LoginWebResponse data = JsonSerializer.Deserialize<LoginWebResponse>(body, _jsonOptions);
		if (string.IsNullOrWhiteSpace(data?.P2Key))
		{
			throw new InvalidOperationException("Player2 local login response missing p2Key.");
		}
		return data.P2Key;
	}

	public async Task<DeviceAuthStartResponse> StartDeviceAuthAsync(string authBaseUrl, string gameClientId, CancellationToken ct)
	{
		string url = authBaseUrl.TrimEnd('/') + "/login/device/new";
		Dictionary<string, string>[] payloadAttempts = new Dictionary<string, string>[2]
		{
			new Dictionary<string, string> { ["game_client_id"] = gameClientId },
			new Dictionary<string, string> { ["client_id"] = gameClientId }
		};
		DeviceAuthStartAttemptResult lastFailure = null;
		for (int i = 0; i < payloadAttempts.Length; i++)
		{
			DeviceAuthStartAttemptResult attempt = await TryStartDeviceAuthAsync(url, payloadAttempts[i], ct);
			if (attempt.IsSuccessStatusCode)
			{
				DeviceAuthStartResponse data = ParseDeviceAuthStartResponse(attempt.Body);
				if (string.IsNullOrWhiteSpace(data.DeviceCode))
				{
					throw new InvalidOperationException("Player2 device auth start missing device_code. Response: " + TrimForLog(attempt.Body));
				}
				return data;
			}
			lastFailure = attempt;
			if (i != 0 || (attempt.StatusCode != HttpStatusCode.BadRequest && attempt.StatusCode != HttpStatusCode.UnprocessableEntity))
			{
				break;
			}
		}
		if (lastFailure == null)
		{
			throw new HttpRequestException("Player2 device auth start failed.", null, HttpStatusCode.BadRequest);
		}
		string error = BuildDeviceAuthStartErrorMessage(lastFailure);
		throw new HttpRequestException(error, null, lastFailure.StatusCode);
	}

	public async Task<DeviceAuthTokenPollResult> PollDeviceAuthTokenAsync(string authBaseUrl, string deviceCode, CancellationToken ct, string? gameClientId = null, string? userCode = null)
	{
		string url = authBaseUrl.TrimEnd('/') + "/login/device/token";
		List<Dictionary<string, string>> payloadAttempts = BuildDeviceAuthTokenPayloadAttempts(deviceCode, gameClientId, userCode);
		if (payloadAttempts.Count == 0)
		{
			payloadAttempts.Add(new Dictionary<string, string> { ["device_code"] = deviceCode });
		}
		DeviceAuthTokenPollResult bestPending = null;
		for (int i = 0; i < payloadAttempts.Count; i++)
		{
			Dictionary<string, string> payload = payloadAttempts[i];
			for (int asFormUrlEncoded = 0; asFormUrlEncoded < 2; asFormUrlEncoded++)
			{
				DeviceAuthTokenPollResult parsed = ParseDeviceAuthTokenPollResult(await TryPollDeviceAuthTokenAsync(url, payload, ct, asFormUrlEncoded == 1));
				if (parsed.IsAuthorized)
				{
					return parsed;
				}
				if (parsed.IsTerminalFailure)
				{
					return parsed;
				}
				if (bestPending == null || !string.IsNullOrWhiteSpace(parsed.ErrorMessage))
				{
					bestPending = parsed;
				}
			}
		}
		return bestPending ?? new DeviceAuthTokenPollResult
		{
			Status = "pending"
		};
	}

	private static List<Dictionary<string, string>> BuildDeviceAuthTokenPayloadAttempts(string deviceCode, string? gameClientId, string? userCode)
	{
		List<Dictionary<string, string>> attempts = new List<Dictionary<string, string>>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		AddAttempt(new (string, string)[1] { ("device_code", deviceCode) });
		AddAttempt(new (string, string)[1] { ("deviceCode", deviceCode) });
		AddAttempt(new (string, string)[2]
		{
			("device_code", deviceCode),
			("client_id", gameClientId)
		});
		AddAttempt(new (string, string)[2]
		{
			("device_code", deviceCode),
			("game_client_id", gameClientId)
		});
		AddAttempt(new (string, string)[2]
		{
			("deviceCode", deviceCode),
			("clientId", gameClientId)
		});
		AddAttempt(new (string, string)[2]
		{
			("deviceCode", deviceCode),
			("gameClientId", gameClientId)
		});
		AddAttempt(new (string, string)[3]
		{
			("grant_type", "urn:ietf:params:oauth:grant-type:device_code"),
			("device_code", deviceCode),
			("client_id", gameClientId)
		});
		AddAttempt(new (string, string)[3]
		{
			("grant_type", "urn:ietf:params:oauth:grant-type:device_code"),
			("device_code", deviceCode),
			("game_client_id", gameClientId)
		});
		AddAttempt(new (string, string)[3]
		{
			("grantType", "urn:ietf:params:oauth:grant-type:device_code"),
			("deviceCode", deviceCode),
			("clientId", gameClientId)
		});
		AddAttempt(new (string, string)[3]
		{
			("device_code", deviceCode),
			("user_code", userCode),
			("client_id", gameClientId)
		});
		AddAttempt(new (string, string)[3]
		{
			("deviceCode", deviceCode),
			("userCode", userCode),
			("clientId", gameClientId)
		});
		return attempts;
		void AddAttempt((string Key, string? Value)[] entries)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
			for (int i = 0; i < entries.Length; i++)
			{
				var (text, text2) = entries[i];
				if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2))
				{
					dictionary[text] = text2.Trim();
				}
			}
			if (dictionary.Count != 0)
			{
				string item = string.Join("|", from p in dictionary.OrderBy((KeyValuePair<string, string> p) => p.Key, StringComparer.Ordinal)
					select p.Key + "=" + p.Value);
				if (seen.Add(item))
				{
					attempts.Add(dictionary);
				}
			}
		}
	}

	private async Task<DeviceAuthTokenPollAttemptResult> TryPollDeviceAuthTokenAsync(string url, Dictionary<string, string> payload, CancellationToken ct, bool useFormUrlEncoded)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(HttpMethod.Post, url);
		if (useFormUrlEncoded)
		{
			msg.Content = new FormUrlEncodedContent(payload);
		}
		else
		{
			msg.Content = new StringContent(JsonSerializer.Serialize(payload, _jsonOptions), Encoding.UTF8, "application/json");
		}
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, IEnumerable<string>> header in res.Headers)
		{
			string value = header.Value.FirstOrDefault();
			if (!string.IsNullOrWhiteSpace(value))
			{
				headers[header.Key] = value;
			}
		}
		foreach (KeyValuePair<string, IEnumerable<string>> header2 in res.Content.Headers)
		{
			string value2 = header2.Value.FirstOrDefault();
			if (!string.IsNullOrWhiteSpace(value2))
			{
				headers[header2.Key] = value2;
			}
		}
		return new DeviceAuthTokenPollAttemptResult
		{
			IsSuccessStatusCode = res.IsSuccessStatusCode,
			StatusCode = res.StatusCode,
			Body = body,
			Headers = headers
		};
	}

	private DeviceAuthTokenPollResult ParseDeviceAuthTokenPollResult(DeviceAuthTokenPollAttemptResult attempt)
	{
		string text = TryExtractDeviceAuthTokenKey(attempt.Body);
		if (string.IsNullOrWhiteSpace(text))
		{
			text = TryExtractDeviceAuthTokenFromHeaders(attempt.Headers);
		}
		if (!string.IsNullOrWhiteSpace(text))
		{
			return new DeviceAuthTokenPollResult
			{
				Status = "authorized",
				P2Key = text
			};
		}
		string text2 = ParseDeviceAuthStatus(attempt.Body, attempt.StatusCode);
		string text3 = ParseDeviceAuthMessage(attempt.Body);
		if (string.Equals(text2, "authorized", StringComparison.OrdinalIgnoreCase))
		{
			return new DeviceAuthTokenPollResult
			{
				Status = "authorized",
				P2Key = text,
				ErrorMessage = text3
			};
		}
		if (IsTerminalStatus(text2))
		{
			return new DeviceAuthTokenPollResult
			{
				Status = text2,
				ErrorMessage = (string.IsNullOrWhiteSpace(text3) ? $"HTTP {(int)attempt.StatusCode} ({attempt.StatusCode})" : text3)
			};
		}
		if (attempt.StatusCode >= HttpStatusCode.BadRequest && IsPendingStatus(text2))
		{
			return new DeviceAuthTokenPollResult
			{
				Status = "pending",
				ErrorMessage = text3
			};
		}
		return new DeviceAuthTokenPollResult
		{
			Status = text2,
			ErrorMessage = text3
		};
	}

	private static string TryExtractDeviceAuthTokenFromHeaders(IReadOnlyDictionary<string, string> headers)
	{
		if (headers == null || headers.Count == 0)
		{
			return string.Empty;
		}
		string[] array = new string[5] { "x-p2key", "x-p2-key", "x-player2-key", "p2key", "authorization" };
		for (int i = 0; i < array.Length; i++)
		{
			if (headers.TryGetValue(array[i], out string value) && !string.IsNullOrWhiteSpace(value))
			{
				string text = value.Trim();
				if (text.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
				{
					string text2 = text;
					text = text2.Substring(7, text2.Length - 7).Trim();
				}
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
		}
		return string.Empty;
	}

	private static string ParseDeviceAuthStatus(string body, HttpStatusCode statusCode)
	{
		string text = "pending";
		if (string.IsNullOrWhiteSpace(body))
		{
			return text;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return text;
			}
			string text2 = TryGetStringByAliases(rootElement, "status", "state", "result", "error");
			if (string.IsNullOrWhiteSpace(text2))
			{
				text2 = TryExtractDeviceAuthStatusFromElement(rootElement);
			}
			if (string.IsNullOrWhiteSpace(text2))
			{
				bool flag = TryGetPropertyCaseInsensitive(rootElement, "authorized", out var value);
				bool flag2 = flag;
				if (flag2)
				{
					JsonValueKind valueKind = value.ValueKind;
					bool flag3 = valueKind - 5 <= JsonValueKind.Object;
					flag2 = flag3;
				}
				if (flag2)
				{
					text2 = (value.GetBoolean() ? "authorized" : text);
				}
			}
			if (string.IsNullOrWhiteSpace(text2))
			{
				return text;
			}
			string text3 = text2.Trim().ToLowerInvariant();
			if (1 == 0)
			{
			}
			string result = text3 switch
			{
				"approved" => "authorized", 
				"authorized" => "authorized", 
				"success" => "authorized", 
				"ok" => "authorized", 
				"authorization_pending" => "pending", 
				"authorizationpending" => "pending", 
				"pending" => "pending", 
				"waiting" => "pending", 
				"slow_down" => "pending", 
				"slowdown" => "pending", 
				"expired_token" => "expired", 
				"access_denied" => "denied", 
				"accessdenied" => "denied", 
				"invalid_client" => "invalid", 
				"invalidclient" => "invalid", 
				"unauthorized_client" => "invalid", 
				"unauthorizedclient" => "invalid", 
				"invalid_request" => "pending", 
				"invalidrequest" => "pending", 
				"bad_request" => "pending", 
				"badrequest" => "pending", 
				_ => text3, 
			};
			if (1 == 0)
			{
			}
			return result;
		}
		catch
		{
			return text;
		}
	}

	private static string TryExtractDeviceAuthStatusFromElement(JsonElement element)
	{
		switch (element.ValueKind)
		{
		case JsonValueKind.Object:
		{
			string text2 = TryGetStringByAliases(element, "status", "state", "result", "error");
			if (!string.IsNullOrWhiteSpace(text2))
			{
				return text2;
			}
			foreach (JsonProperty item in element.EnumerateObject())
			{
				string text3 = TryExtractDeviceAuthStatusFromElement(item.Value);
				if (!string.IsNullOrWhiteSpace(text3))
				{
					return text3;
				}
			}
			return string.Empty;
		}
		case JsonValueKind.Array:
			foreach (JsonElement item2 in element.EnumerateArray())
			{
				string text = TryExtractDeviceAuthStatusFromElement(item2);
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
			return string.Empty;
		default:
			return string.Empty;
		}
	}

	private static string? ParseDeviceAuthMessage(string body)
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
				return TrimForLog(body);
			}
			string text = TryGetStringByAliases(rootElement, "message", "detail", "error_description", "description");
			return string.IsNullOrWhiteSpace(text) ? null : text;
		}
		catch
		{
			return TrimForLog(body);
		}
	}

	private static bool IsPendingStatus(string status)
	{
		switch ((status ?? string.Empty).Trim().ToLowerInvariant())
		{
		case "pending":
		case "authorization_pending":
		case "waiting":
		case "slow_down":
			return true;
		default:
			return false;
		}
	}

	private static bool IsTerminalStatus(string status)
	{
		switch ((status ?? string.Empty).Trim().ToLowerInvariant())
		{
		case "expired":
		case "denied":
		case "invalid":
		case "error":
		case "access_denied":
		case "accessdenied":
		case "expired_token":
		case "expiredtoken":
		case "invalid_client":
		case "invalidclient":
		case "unauthorized_client":
		case "unauthorizedclient":
			return true;
		default:
			return false;
		}
	}

	private static string TryExtractDeviceAuthTokenKey(string body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return string.Empty;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			return TryExtractDeviceAuthTokenFromElement(jsonDocument.RootElement);
		}
		catch
		{
			return string.Empty;
		}
	}

	private static string TryExtractDeviceAuthTokenFromElement(JsonElement element)
	{
		switch (element.ValueKind)
		{
		case JsonValueKind.Object:
		{
			string text2 = TryGetStringByAliases(element, "p2key", "p2Key", "p2_key", "access_token", "accessToken", "auth_token", "authToken", "token");
			if (!string.IsNullOrWhiteSpace(text2))
			{
				return text2;
			}
			foreach (JsonProperty item in element.EnumerateObject())
			{
				string text3 = TryExtractDeviceAuthTokenFromElement(item.Value);
				if (!string.IsNullOrWhiteSpace(text3))
				{
					return text3;
				}
			}
			return string.Empty;
		}
		case JsonValueKind.Array:
			foreach (JsonElement item2 in element.EnumerateArray())
			{
				string text = TryExtractDeviceAuthTokenFromElement(item2);
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
			return string.Empty;
		default:
			return string.Empty;
		}
	}

	private async Task<DeviceAuthStartAttemptResult> TryStartDeviceAuthAsync(string url, Dictionary<string, string> payload, CancellationToken ct)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(HttpMethod.Post, url)
		{
			Content = new StringContent(JsonSerializer.Serialize(payload, _jsonOptions), Encoding.UTF8, "application/json")
		};
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		return new DeviceAuthStartAttemptResult
		{
			IsSuccessStatusCode = res.IsSuccessStatusCode,
			StatusCode = res.StatusCode,
			Body = body
		};
	}

	private static string BuildDeviceAuthStartErrorMessage(DeviceAuthStartAttemptResult attempt)
	{
		string text = $"Player2 device auth start failed: {(int)attempt.StatusCode} ({attempt.StatusCode}).";
		string text2 = TryExtractApiErrorMessage(attempt.Body);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return text;
		}
		return text + " " + text2;
	}

	private static string TryExtractApiErrorMessage(string body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return string.Empty;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return TrimForLog(body);
			}
			if (TryGetPropertyCaseInsensitive(rootElement, "message", out var value) && value.ValueKind == JsonValueKind.String)
			{
				return TrimForLog(value.GetString());
			}
			if (TryGetPropertyCaseInsensitive(rootElement, "error_description", out var value2) && value2.ValueKind == JsonValueKind.String)
			{
				return TrimForLog(value2.GetString());
			}
			if (TryGetPropertyCaseInsensitive(rootElement, "error", out var value3) && value3.ValueKind == JsonValueKind.String)
			{
				return TrimForLog(value3.GetString());
			}
			if (TryGetPropertyCaseInsensitive(rootElement, "detail", out var value4) && value4.ValueKind == JsonValueKind.String)
			{
				return TrimForLog(value4.GetString());
			}
		}
		catch
		{
		}
		return TrimForLog(body);
	}

	private static DeviceAuthStartResponse ParseDeviceAuthStartResponse(string body)
	{
		DeviceAuthStartResponse deviceAuthStartResponse = JsonSerializer.Deserialize<DeviceAuthStartResponse>(body) ?? new DeviceAuthStartResponse();
		if (string.IsNullOrWhiteSpace(body))
		{
			return deviceAuthStartResponse;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(body);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return deviceAuthStartResponse;
			}
			deviceAuthStartResponse.DeviceCode = FirstNonEmpty(deviceAuthStartResponse.DeviceCode, TryGetStringByAliases(rootElement, "device_code", "deviceCode"));
			deviceAuthStartResponse.UserCode = FirstNonEmpty(deviceAuthStartResponse.UserCode, TryGetStringByAliases(rootElement, "user_code", "userCode"));
			deviceAuthStartResponse.VerificationUri = FirstNonEmpty(deviceAuthStartResponse.VerificationUri, TryGetStringByAliases(rootElement, "verification_uri", "verificationUri"));
			deviceAuthStartResponse.VerificationUrl = FirstNonEmpty(deviceAuthStartResponse.VerificationUrl, TryGetStringByAliases(rootElement, "verification_url", "verificationUrl", "verification_uri_complete", "verificationUriComplete"));
			deviceAuthStartResponse.ExpiresIn = FirstNonDefault(deviceAuthStartResponse.ExpiresIn, TryGetIntByAliases(rootElement, "expires_in", "expiresIn"));
			deviceAuthStartResponse.IntervalSeconds = FirstNonDefault(deviceAuthStartResponse.IntervalSeconds, TryGetIntByAliases(rootElement, "interval", "interval_seconds", "intervalSeconds"));
		}
		catch
		{
		}
		return deviceAuthStartResponse;
	}

	private static string FirstNonEmpty(string current, string candidate)
	{
		return (string.IsNullOrWhiteSpace(current) && !string.IsNullOrWhiteSpace(candidate)) ? candidate : current;
	}

	private static int FirstNonDefault(int current, int candidate)
	{
		return (current > 0) ? current : candidate;
	}

	private static string TryGetStringByAliases(JsonElement root, params string[] aliases)
	{
		for (int i = 0; i < aliases.Length; i++)
		{
			if (TryGetPropertyCaseInsensitive(root, aliases[i], out var value) && value.ValueKind == JsonValueKind.String)
			{
				string text = value.GetString();
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text.Trim();
				}
			}
		}
		return string.Empty;
	}

	private static int TryGetIntByAliases(JsonElement root, params string[] aliases)
	{
		for (int i = 0; i < aliases.Length; i++)
		{
			if (TryGetPropertyCaseInsensitive(root, aliases[i], out var value))
			{
				if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var value2))
				{
					return value2;
				}
				if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out var result))
				{
					return result;
				}
			}
		}
		return 0;
	}

	private static string TrimForLog(string? text)
	{
		string text2 = (text ?? string.Empty).Trim();
		if (text2.Length <= 180)
		{
			return text2;
		}
		return text2.Substring(0, 177) + "...";
	}

	public async Task<string> SpawnNpcAsync(string apiBaseUrl, string p2Key, SpawnNpcRequest req, CancellationToken ct)
	{
		string url = BuildNpcUrl(apiBaseUrl, "npcs/spawn");
		string payload = (IsDesktopGameScopedNpcUrl(apiBaseUrl) ? JsonSerializer.Serialize(BuildDesktopSpawnRequest(req), _jsonOptions) : JsonSerializer.Serialize(req, _jsonOptions));
		using HttpRequestMessage msg = new HttpRequestMessage(HttpMethod.Post, url)
		{
			Content = new StringContent(payload, Encoding.UTF8, "application/json")
		};
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		res.EnsureSuccessStatusCode();
		string npcId = TryParseSpawnNpcId(body, out string rawBodyExcerpt);
		if (string.IsNullOrWhiteSpace(npcId))
		{
			throw new InvalidOperationException("Player2 spawn response did not contain an npc id. Raw body (first 200 chars): " + rawBodyExcerpt);
		}
		return npcId;
	}

	private string? TryParseSpawnNpcId(string body, out string rawBodyExcerpt)
	{
		rawBodyExcerpt = string.Empty;
		try
		{
			string text = JsonSerializer.Deserialize<string>(body, _jsonOptions);
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text;
			}
		}
		catch (JsonException)
		{
		}
		string text2 = body.Trim().Trim('"').Trim();
		if (Guid.TryParse(text2, out var _))
		{
			return text2;
		}
		rawBodyExcerpt = ((text2.Length <= 200) ? text2 : (text2.Substring(0, 200) + "..."));
		return null;
	}

	private bool IsDesktopGameScopedNpcUrl(string apiBaseUrl)
	{
		if (string.IsNullOrWhiteSpace(_desktopGameId))
		{
			return false;
		}
		if (!Uri.TryCreate(apiBaseUrl.TrimEnd('/'), UriKind.Absolute, out Uri result))
		{
			return false;
		}
		return result.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || result.Host.Equals("127.0.0.1", StringComparison.Ordinal);
	}

	private static object BuildDesktopSpawnRequest(SpawnNpcRequest req)
	{
		return new
		{
			short_name = req.ShortName,
			name = req.Name,
			character_description = req.CharacterDescription,
			system_prompt = req.SystemPrompt,
			keep_game_state = req.KeepGameState,
			commands = req.Commands,
			voice_id = "test"
		};
	}

	public async Task<string?> SendNpcChatAsync(string apiBaseUrl, string p2Key, string npcId, NpcChatRequest req, CancellationToken ct)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
		{
			Content = new StringContent(JsonSerializer.Serialize(req, _jsonOptions), Encoding.UTF8, "application/json")
		};
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		res.EnsureSuccessStatusCode();
		return string.IsNullOrWhiteSpace(body) ? null : body;
	}

	public async Task<JoulesResponse> GetJoulesAsync(string apiBaseUrl, string p2Key, CancellationToken ct)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(requestUri: apiBaseUrl.TrimEnd('/') + "/joules", method: HttpMethod.Get);
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		res.EnsureSuccessStatusCode();
		JoulesResponse data = JsonSerializer.Deserialize<JoulesResponse>(body, _jsonOptions);
		return data ?? new JoulesResponse();
	}

	public async Task PingHealthAsync(string apiBaseUrl, string p2Key, CancellationToken ct)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(requestUri: apiBaseUrl.TrimEnd('/') + "/health", method: HttpMethod.Get);
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		using HttpResponseMessage res = await _http.SendAsync(msg, ct);
		res.EnsureSuccessStatusCode();
	}

	public async Task<string> GenerateSensationalHeadlineAsync(string apiBaseUrl, string p2Key, string articleTitle, string articleCategory, string articleContent, CancellationToken ct)
	{
		string headline = await TryGenerateSensationalHeadlineAsync(apiBaseUrl, p2Key, articleTitle, articleCategory, articleContent, ct);
		return string.IsNullOrWhiteSpace(headline) ? FallbackHeadline(articleTitle) : headline;
	}

	public async Task<string?> TryGenerateSensationalHeadlineAsync(string articleTitle, string articleCategory, string articleContent, CancellationToken ct)
	{
		if (string.IsNullOrEmpty(_apiBaseUrl) || string.IsNullOrEmpty(_p2Key))
		{
			return null;
		}
		return await TryGenerateSensationalHeadlineCoreAsync(_apiBaseUrl, _p2Key, articleTitle, articleCategory, articleContent, ct);
	}

	public async Task<string?> TryGenerateSensationalHeadlineAsync(string apiBaseUrl, string p2Key, string articleTitle, string articleCategory, string articleContent, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return null;
		}
		return await TryGenerateSensationalHeadlineCoreAsync(apiBaseUrl, p2Key, articleTitle, articleCategory, articleContent, ct);
	}

	private async Task<string?> TryGenerateSensationalHeadlineCoreAsync(string apiBaseUrl, string p2Key, string articleTitle, string articleCategory, string articleContent, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return null;
		}
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureHeadlineEditorNpcIdAsync(apiBaseUrl, p2Key, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				string prompt = BuildHeadlinePrompt(articleTitle, articleCategory, articleContent);
				TownProfile townProfile = ResolveActiveTownProfile();
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = townProfile.NewspaperDeskName,
						SenderMessage = prompt,
						GameStateInfo = "headline_request:" + articleTitle
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				DateTime sentUtc = DateTime.UtcNow;
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				RememberUsedNewspaperReply(TryExtractLatestMessage(body));
				string immediateHeadline = SanitizeHeadline(TryExtractLatestMessage(body), articleTitle);
				if (!string.IsNullOrWhiteSpace(immediateHeadline))
				{
					return immediateHeadline;
				}
				string text = ((!IsDesktopGameScopedActive) ? (await WaitForNewspaperReplyAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, sentUtc, ct, (string m) => !string.IsNullOrWhiteSpace(SanitizeHeadline(m, articleTitle)))) : (await WaitForScopedReplyMessageAsync(npcId, sentUtc, ct, (string m) => !string.IsNullOrWhiteSpace(SanitizeHeadline(m, articleTitle)))));
				string reply = text;
				string scopedHeadline = SanitizeHeadline(reply, articleTitle);
				if (!string.IsNullOrWhiteSpace(scopedHeadline))
				{
					return scopedHeadline;
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				_headlineEditorNpcId = null;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("[Player2Client] GenerateSensationalHeadlineAsync EXCEPTION: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)0);
				}
				break;
			}
		}
		return null;
	}

	public async Task<string?> GenerateTextAsync(string purpose, string systemPrompt, string userPrompt, Func<string, bool>? isAcceptable, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(_apiBaseUrl) || string.IsNullOrWhiteSpace(_p2Key) || string.IsNullOrWhiteSpace(userPrompt))
		{
			return null;
		}
		string apiBaseUrl = _apiBaseUrl;
		string p2Key = _p2Key;
		string sessionKey = $"{purpose}|{systemPrompt.GetHashCode()}";
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureAddonPurposeNpcIdAsync(apiBaseUrl, p2Key, sessionKey, purpose, systemPrompt, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = "Game",
						SenderMessage = userPrompt,
						GameStateInfo = "addon_request:" + purpose
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				DateTime sentUtc = DateTime.UtcNow;
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				string immediate = TryExtractLatestMessage(body);
				if (!string.IsNullOrWhiteSpace(immediate) && Accept(immediate))
				{
					return StripSpeakerTag(immediate);
				}
				string text = ((!IsDesktopGameScopedActive) ? (await WaitForNewspaperReplyAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, sentUtc, ct, Accept)) : (await WaitForScopedReplyMessageAsync(npcId, sentUtc, ct, Accept)));
				string reply = text;
				if (!string.IsNullOrWhiteSpace(reply) && Accept(reply))
				{
					return StripSpeakerTag(reply);
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				lock (_addonPurposeNpcIdByKey)
				{
					_addonPurposeNpcIdByKey.Remove(sessionKey);
				}
			}
			catch (Exception ex2) when (!(ex2 is OperationCanceledException) || !ct.IsCancellationRequested)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log($"[Player2Client] GenerateTextAsync({purpose}) EXCEPTION: {ex2.GetType().Name}: {ex2.Message}", (LogLevel)0);
				}
				break;
			}
		}
		return null;
		bool Accept(string reply2)
		{
			return isAcceptable == null || isAcceptable(StripSpeakerTag(reply2));
		}
	}

	private async Task<string> EnsureAddonPurposeNpcIdAsync(string apiBaseUrl, string p2Key, string sessionKey, string purpose, string systemPrompt, CancellationToken ct)
	{
		lock (_addonPurposeNpcIdByKey)
		{
			if (_addonPurposeNpcIdByKey.TryGetValue(sessionKey, out string cached))
			{
				return cached;
			}
		}
		await _addonPurposeNpcLock.WaitAsync(ct);
		try
		{
			lock (_addonPurposeNpcIdByKey)
			{
				if (_addonPurposeNpcIdByKey.TryGetValue(sessionKey, out string cached2))
				{
					return cached2;
				}
			}
			SpawnNpcRequest req = new SpawnNpcRequest
			{
				ShortName = purpose,
				Name = purpose,
				CharacterDescription = "Writer for " + purpose + ".",
				SystemPrompt = systemPrompt + " " + I18n.BuildPromptLanguageInstruction(),
				KeepGameState = true,
				Commands = new List<SpawnNpcCommand>()
			};
			string npcId = await SpawnNpcAsync(apiBaseUrl, p2Key, req, ct);
			lock (_addonPurposeNpcIdByKey)
			{
				_addonPurposeNpcIdByKey[sessionKey] = npcId;
			}
			return npcId;
		}
		finally
		{
			_addonPurposeNpcLock.Release();
		}
	}

	private static string StripSpeakerTag(string reply)
	{
		string text = reply.Trim();
		if (text.StartsWith("<", StringComparison.Ordinal))
		{
			int num = text.IndexOf('>');
			if (num > 0 && !text.Substring(1, num - 1).Contains(':'))
			{
				string text2 = text;
				int num2 = num + 1;
				return text2.Substring(num2, text2.Length - num2).Trim();
			}
		}
		return text;
	}

	private async Task<string> EnsureHeadlineEditorNpcIdAsync(string apiBaseUrl, string p2Key, CancellationToken ct)
	{
		if (!string.IsNullOrWhiteSpace(_headlineEditorNpcId))
		{
			return _headlineEditorNpcId;
		}
		await _headlineEditorNpcLock.WaitAsync(ct);
		try
		{
			if (!string.IsNullOrWhiteSpace(_headlineEditorNpcId))
			{
				return _headlineEditorNpcId;
			}
			string languageRule = I18n.BuildPromptLanguageInstruction();
			TownProfile townProfile = ResolveActiveTownProfile();
			SpawnNpcRequest req = new SpawnNpcRequest
			{
				ShortName = "Editor",
				Name = townProfile.NewspaperEditorName,
				CharacterDescription = "Town newspaper editor writing short, dramatic headlines and stories from supplied facts.",
				SystemPrompt = "Write one sensational tabloid-style newspaper headline per request. Keep it concise (roughly 4-10 words), punchy, and readable. Every fact in it must come from the article you are given: never add names, places, numbers or events. Keep the article's tense: never present a suggestion, wish, forecast or list as something that already happened. " + languageRule + " Reply with headline text only.",
				KeepGameState = true,
				Commands = new List<SpawnNpcCommand>()
			};
			_headlineEditorNpcId = await SpawnNpcAsync(apiBaseUrl, p2Key, req, ct);
			return _headlineEditorNpcId;
		}
		finally
		{
			_headlineEditorNpcLock.Release();
		}
	}

	private async Task<string?> WaitForFreshHeadlineFromHistoryAsync(string apiBaseUrl, string p2Key, string npcId, string? previousHistoryMessage, CancellationToken ct, Func<string, bool>? isUsable = null)
	{
		if (IsDesktopGameScopedActive)
		{
			return null;
		}
		for (int i = 0; i < 20; i++)
		{
			ct.ThrowIfCancellationRequested();
			string latest = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
			if (!string.IsNullOrWhiteSpace(latest) && !string.Equals(latest, previousHistoryMessage, StringComparison.Ordinal) && (isUsable?.Invoke(latest) ?? true))
			{
				return latest;
			}
			if (i < 19)
			{
				await Task.Delay(300, ct);
			}
		}
		return null;
	}

	private async Task<string?> WaitForScopedReplyMessageAsync(string npcId, DateTime sentUtc, CancellationToken ct, Func<string, bool>? isAcceptable = null)
	{
		if (_scopedReplyWaitHook == null)
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log("[Player2Client] ScopedWait hook null for npc=" + npcId, (LogLevel)0);
			}
			return null;
		}
		using CancellationTokenSource waitCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		waitCts.CancelAfter(TimeSpan.FromSeconds(45.0));
		int rejections = 0;
		try
		{
			if (isAcceptable == null)
			{
				return await _scopedReplyWaitHook(npcId, sentUtc, waitCts.Token);
			}
			string result;
			while (true)
			{
				result = await _scopedReplyWaitHook(npcId, sentUtc, waitCts.Token);
				if (!string.IsNullOrWhiteSpace(result) && isAcceptable(result))
				{
					break;
				}
				IMonitor? monitor2 = _monitor;
				if (monitor2 != null)
				{
					monitor2.Log($"[Player2Client] ScopedWait rejected ({rejections}) for npc={npcId}: len={result?.Length ?? 0} head={((result == null) ? "null" : result.Substring(0, Math.Min(80, result.Length)))}", (LogLevel)0);
				}
				rejections++;
				await Task.Delay(500, waitCts.Token);
			}
			return result;
		}
		catch (OperationCanceledException) when (!ct.IsCancellationRequested)
		{
			return null;
		}
	}

	private bool IsUsedNewspaperReply(string reply)
	{
		lock (_usedNewspaperReplies)
		{
			return _usedNewspaperReplies.Contains(BuildUsedNewspaperReplyKey(reply));
		}
	}

	private static string BuildUsedNewspaperReplyKey(string reply)
	{
		string source = Regex.Replace(reply, "<[^>]*>", string.Empty);
		return new string(source.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}

	private void RememberUsedNewspaperReply(string? reply)
	{
		if (string.IsNullOrWhiteSpace(reply))
		{
			return;
		}
		lock (_usedNewspaperReplies)
		{
			if (_usedNewspaperReplies.Count >= 64)
			{
				_usedNewspaperReplies.Clear();
			}
			_usedNewspaperReplies.Add(BuildUsedNewspaperReplyKey(reply));
		}
	}

	private async Task<string?> WaitForNewspaperReplyAsync(string apiBaseUrl, string p2Key, string npcId, string? previousHistoryMessage, DateTime sentUtc, CancellationToken ct, Func<string, bool>? isAcceptable = null)
	{
		using (CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
		{
			Task<string?> pumpTask = ((_scopedReplyWaitHook != null) ? WaitForScopedReplyMessageAsync(npcId, sentUtc, linkedCts.Token, Accept) : Task.FromResult<string>(null));
			Task<string?> historyTask = WaitForFreshHeadlineFromHistoryAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, linkedCts.Token, Accept);
			try
			{
				List<Task<string?>> waiting = new List<Task<string>> { pumpTask, historyTask };
				while (waiting.Count > 0)
				{
					Task<string> finished = await Task.WhenAny(waiting);
					waiting.Remove(finished);
					string result;
					try
					{
						result = await finished;
					}
					catch (OperationCanceledException) when (!ct.IsCancellationRequested)
					{
						result = null;
					}
					if (!string.IsNullOrWhiteSpace(result) && Accept(result))
					{
						IMonitor? monitor = _monitor;
						if (monitor != null)
						{
							monitor.Log($"[Player2Client] NewspaperReply race won by {((finished == pumpTask) ? "pump" : "history")}: len={result.Length}", (LogLevel)0);
						}
						RememberUsedNewspaperReply(result);
						return result;
					}
				}
				IMonitor? monitor2 = _monitor;
				if (monitor2 != null)
				{
					monitor2.Log("[Player2Client] NewspaperReply race: both tasks completed with no acceptable result", (LogLevel)0);
				}
				return null;
			}
			finally
			{
				linkedCts.Cancel();
				pumpTask.ContinueWith((Task<string?> t) => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
				historyTask.ContinueWith((Task<string?> t) => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
			}
		}
		bool Accept(string reply)
		{
			return !IsUsedNewspaperReply(reply) && (isAcceptable == null || isAcceptable(reply));
		}
	}

	public async Task<string?> TryGetLatestNpcHistoryMessageAsync(string apiBaseUrl, string p2Key, string npcId, CancellationToken ct)
	{
		return (await TryGetLatestNpcHistorySnapshotAsync(apiBaseUrl, p2Key, npcId, ct))?.LatestMessage;
	}

	public async Task<NpcHistorySnapshot?> TryGetLatestNpcHistorySnapshotAsync(string apiBaseUrl, string p2Key, string npcId, CancellationToken ct)
	{
		try
		{
			using HttpRequestMessage msg = new HttpRequestMessage(requestUri: apiBaseUrl.TrimEnd('/') + "/npcs/" + Uri.EscapeDataString(npcId) + "/history", method: HttpMethod.Get);
			msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
			using HttpResponseMessage res = await _http.SendAsync(msg, ct);
			if (!res.IsSuccessStatusCode)
			{
				return null;
			}
			string body = await res.Content.ReadAsStringAsync(ct);
			return new NpcHistorySnapshot
			{
				LatestMessage = TryExtractLatestMessage(body),
				SnapshotHash = ComputeSnapshotHash(body)
			};
		}
		catch
		{
			return null;
		}
	}

	private async Task<string?> TryGetLatestNpcMessageFromHistoryAsync(string apiBaseUrl, string p2Key, string npcId, CancellationToken ct)
	{
		return (await TryGetLatestNpcHistorySnapshotAsync(apiBaseUrl, p2Key, npcId, ct))?.LatestMessage;
	}

	private static string ComputeSnapshotHash(string payload)
	{
		string s = payload ?? string.Empty;
		byte[] bytes = Encoding.UTF8.GetBytes(s);
		byte[] inArray = SHA256.HashData(bytes);
		return Convert.ToHexString(inArray);
	}

	private static string BuildHeadlinePrompt(string articleTitle, string articleCategory, string articleContent)
	{
		string value = I18n.BuildPromptLanguageInstruction();
		return $"You are a tabloid newspaper editor. Convert this article into one sensational but concise headline. Keep it short and punchy (roughly 4-10 words), with no extra commentary. Every fact in it must come from the article: no names, places, numbers or events it does not contain. Keep the article's tense: never present a suggestion, wish, forecast or list as something that already happened. {value}\n\nTitle: {articleTitle}\nCategory: {articleCategory}\nContent: {articleContent}\n\nRespond with ONLY the headline. Make it exciting and dramatic like a small-town tabloid, using only the article's facts.";
	}

	public async Task<string?> TryGenerateMagicianFlavorAsync(GenerateMagicianFlavorRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(_apiBaseUrl) || string.IsNullOrWhiteSpace(_p2Key))
		{
			return null;
		}
		return await TryGenerateMagicianFlavorAsync(_apiBaseUrl, _p2Key, request, ct);
	}

	public async Task<string?> TryGenerateMagicianFlavorAsync(string apiBaseUrl, string p2Key, GenerateMagicianFlavorRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return null;
		}
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureMagicianFlavorNpcIdAsync(apiBaseUrl, p2Key, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				TownProfile townProfile = ResolveActiveTownProfile();
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = townProfile.NewspaperDeskName,
						SenderMessage = BuildMagicianFlavorPrompt(request),
						GameStateInfo = BuildMagicianFlavorStateInfo(request.Context)
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				string immediate = SanitizeMagicianFlavor(TryExtractLatestMessage(body));
				if (!string.IsNullOrWhiteSpace(immediate))
				{
					return immediate;
				}
				string direct = SanitizeMagicianFlavor(body);
				if (!string.IsNullOrWhiteSpace(direct))
				{
					return direct;
				}
				string historyFlavor = SanitizeMagicianFlavor(await WaitForFreshHeadlineFromHistoryAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, ct));
				if (!string.IsNullOrWhiteSpace(historyFlavor))
				{
					return historyFlavor;
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				_magicianFlavorNpcId = null;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("[Player2Client] TryGenerateMagicianFlavorAsync EXCEPTION: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)0);
				}
				break;
			}
		}
		return null;
	}

	private async Task<string> EnsureMagicianFlavorNpcIdAsync(string apiBaseUrl, string p2Key, CancellationToken ct)
	{
		if (!string.IsNullOrWhiteSpace(_magicianFlavorNpcId))
		{
			return _magicianFlavorNpcId;
		}
		await _magicianFlavorNpcLock.WaitAsync(ct);
		try
		{
			if (!string.IsNullOrWhiteSpace(_magicianFlavorNpcId))
			{
				return _magicianFlavorNpcId;
			}
			string languageRule = I18n.BuildPromptLanguageInstruction();
			SpawnNpcRequest req = new SpawnNpcRequest
			{
				ShortName = "Stagehand",
				Name = "Morrow's Stagehand",
				CharacterDescription = "A backstage writer for a shabby town-square magician. Supplies short theatrical asides only.",
				SystemPrompt = "Write one short magician aside per request. Keep it brief, plain text only, no quotes, no JSON, no speaker labels, and no explanations. Never change puzzle facts, numbers, clues, rewards, or outcomes. " + languageRule,
				KeepGameState = true,
				Commands = new List<SpawnNpcCommand>()
			};
			_magicianFlavorNpcId = await SpawnNpcAsync(apiBaseUrl, p2Key, req, ct);
			return _magicianFlavorNpcId;
		}
		finally
		{
			_magicianFlavorNpcLock.Release();
		}
	}

	private static bool IsNpcMissing(HttpRequestException ex)
	{
		switch (ex.StatusCode)
		{
		case HttpStatusCode.NotFound:
		case HttpStatusCode.Gone:
			return true;
		default:
			return false;
		}
	}

	private static string? SanitizeHeadline(string? rawHeadline, string articleTitle)
	{
		if (string.IsNullOrWhiteSpace(rawHeadline))
		{
			return null;
		}
		string headline = rawHeadline.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim()
			.Trim('"')
			.Trim('\'')
			.Trim();
		headline = StripHeadlineMarkup(headline).Trim('"', '\'').Trim();
		if (headline.StartsWith("headline:", StringComparison.OrdinalIgnoreCase))
		{
			string text = headline;
			int length = "headline:".Length;
			headline = text.Substring(length, text.Length - length).Trim();
		}
		if (headline.StartsWith("<", StringComparison.Ordinal))
		{
			int num = headline.IndexOf('>');
			if (num > 0 && num + 1 < headline.Length)
			{
				string text = headline;
				int length = num + 1;
				headline = text.Substring(length, text.Length - length).Trim();
			}
		}
		if (TryExtractStructuredHeadline(headline, out string headline2))
		{
			headline = headline2;
		}
		else if (LooksLikeJsonPayload(headline))
		{
			return null;
		}
		if (LooksLikePromptEcho(headline, articleTitle))
		{
			return null;
		}
		if (!headline.Any(char.IsLetter))
		{
			return null;
		}
		return string.IsNullOrWhiteSpace(headline) ? null : headline;
	}

	private static string BuildMagicianFlavorPrompt(GenerateMagicianFlavorRequest request)
	{
		MagicianFlavorContext magicianFlavorContext = request.Context ?? new MagicianFlavorContext();
		string value = I18n.BuildPromptLanguageInstruction();
		return $"You are writing one short spoken aside for Morrow, a homeless street magician in Stardew Valley. Return one short plain-text line only, under 8 words, easy to understand, no quotes, no JSON, no speaker labels. Use plain everyday words. Do not be poetic, mystical, vague, or dramatic. Do not restate the gameplay line. Do not invent rewards, rules, answers, or clues. {value}\n\nIntent: {magicianFlavorContext.Intent}\nRound mode: {magicianFlavorContext.RoundMode}\nArc stage: {magicianFlavorContext.ArcStageId}\nPlay style: {magicianFlavorContext.PlayStyleTag}\nTheatrical mode: {magicianFlavorContext.TheatricalMode}\nReward claimed today: {magicianFlavorContext.RewardClaimedToday}\nBonus round: {magicianFlavorContext.IsBonusRound}\nConsecutive wins: {magicianFlavorContext.ConsecutiveWins}\nConsecutive losses: {magicianFlavorContext.ConsecutiveLosses}\nAttempts used: {magicianFlavorContext.AttemptsUsed}\nHints used: {magicianFlavorContext.HintsUsed}\nLatest newspaper headline: {magicianFlavorContext.LatestHeadline}\nRecent town rumor: {magicianFlavorContext.RecentTownEventSummary}\nGameplay line that must remain true elsewhere: {magicianFlavorContext.CoreText}\n\n" + "Return only the short aside.";
	}

	private static string BuildMagicianFlavorStateInfo(MagicianFlavorContext? context)
	{
		if (context == null)
		{
			return "magician_flavor";
		}
		return $"magician_flavor:{context.Intent}:{context.RoundMode}:{context.ArcStageId}:{context.PlayStyleTag}:{context.TheatricalMode}";
	}

	private static string? SanitizeMagicianFlavor(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		string text = raw.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim()
			.Trim('"')
			.Trim('\'')
			.Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		if (text.StartsWith("{", StringComparison.Ordinal) || text.StartsWith("[", StringComparison.Ordinal))
		{
			return null;
		}
		if (text.StartsWith("<", StringComparison.Ordinal))
		{
			int num = text.IndexOf('>');
			if (num > 0 && num + 1 < text.Length)
			{
				string text2 = text;
				int num2 = num + 1;
				text = text2.Substring(num2, text2.Length - num2).Trim();
			}
		}
		if (text.StartsWith("aside:", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text;
			int num2 = "aside:".Length;
			text = text2.Substring(num2, text2.Length - num2).Trim();
		}
		if (text.Contains("Return only the short aside", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		if (!text.Any(char.IsLetter))
		{
			return null;
		}
		while (text.Contains("  ", StringComparison.Ordinal))
		{
			text = text.Replace("  ", " ", StringComparison.Ordinal);
		}
		if (text.Length > 48)
		{
			return null;
		}
		if (text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length > 8)
		{
			return null;
		}
		if (text.Count((char ch) => (ch == '!' || ch == '.' || ch == '?') ? true : false) > 1)
		{
			return null;
		}
		text = text.TrimEnd('.', '!', '?').Trim();
		return string.IsNullOrWhiteSpace(text) ? null : text;
	}

	private static bool TryExtractStructuredHeadline(string raw, out string headline)
	{
		headline = string.Empty;
		if (!LooksLikeJsonPayload(raw))
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(raw);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			if (TryGetPropertyCaseInsensitive(rootElement, "headline", out var value) && value.ValueKind == JsonValueKind.String)
			{
				headline = (value.GetString() ?? string.Empty).Trim();
				return !string.IsNullOrWhiteSpace(headline);
			}
			if (!TryGetPropertyCaseInsensitive(rootElement, "articles", out var _) && TryGetPropertyCaseInsensitive(rootElement, "title", out var value3) && value3.ValueKind == JsonValueKind.String)
			{
				headline = (value3.GetString() ?? string.Empty).Trim();
				return !string.IsNullOrWhiteSpace(headline);
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static bool LooksLikeJsonPayload(string text)
	{
		string text2 = (text ?? string.Empty).Trim();
		return text2.StartsWith("{", StringComparison.Ordinal) || text2.StartsWith("[", StringComparison.Ordinal);
	}

	private static bool LooksLikePromptEcho(string text, string articleTitle)
	{
		if (text.Contains("Convert this article into", StringComparison.OrdinalIgnoreCase) || text.Contains("Respond with ONLY the headline", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (text.Contains("Title:", StringComparison.OrdinalIgnoreCase) && text.Contains(articleTitle, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return false;
	}

	private static string? TryExtractLatestMessage(string payload)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return null;
		}
		string text = payload.Trim();
		bool flag = text.StartsWith("{", StringComparison.Ordinal) || text.StartsWith("[", StringComparison.Ordinal);
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(text);
			List<string> list = new List<string>();
			CollectMessageCandidates(jsonDocument.RootElement, list);
			for (int num = list.Count - 1; num >= 0; num--)
			{
				string text2 = list[num]?.Trim();
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2;
				}
			}
		}
		catch
		{
		}
		return flag ? null : text.Trim('"').Trim('\'');
	}

	private static void CollectMessageCandidates(JsonElement element, List<string> candidates)
	{
		switch (element.ValueKind)
		{
		case JsonValueKind.String:
		{
			string text2 = element.GetString();
			if (!string.IsNullOrWhiteSpace(text2))
			{
				candidates.Add(text2);
			}
			break;
		}
		case JsonValueKind.Object:
		{
			foreach (JsonProperty item in element.EnumerateObject())
			{
				if (item.Value.ValueKind == JsonValueKind.String && IsMessageCandidateProperty(item.Name))
				{
					string text = item.Value.GetString();
					if (!string.IsNullOrWhiteSpace(text))
					{
						candidates.Add(text);
					}
				}
				JsonValueKind valueKind = item.Value.ValueKind;
				if (valueKind - 1 <= JsonValueKind.Object)
				{
					CollectMessageCandidates(item.Value, candidates);
				}
			}
			break;
		}
		case JsonValueKind.Array:
		{
			foreach (JsonElement item2 in element.EnumerateArray())
			{
				CollectMessageCandidates(item2, candidates);
			}
			break;
		}
		}
	}

	private static bool IsMessageCandidateProperty(string propertyName)
	{
		switch (propertyName.Replace("_", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant())
		{
		case "message":
		case "headline":
		case "content":
		case "text":
		case "response":
		case "sendermessage":
		case "assistantmessage":
		case "npcmessage":
		case "outputtext":
			return true;
		default:
			return false;
		}
	}

	private static string FallbackHeadline(string title)
	{
		string[] array = new string[4] { "BREAKING:", "SHOCKING:", "URGENT:", "ALERT:" };
		int num = Math.Abs(title.GetHashCode());
		string text = array[num % array.Length];
		string text2 = (string.IsNullOrWhiteSpace(title) ? "Town Buzz" : title.Trim());
		return text + " " + text2 + "!";
	}

	public async Task<List<NewspaperArticle>> GenerateArticlesAsync(GenerateArticlesRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(_apiBaseUrl) || string.IsNullOrWhiteSpace(_p2Key))
		{
			return new List<NewspaperArticle>();
		}
		return await GenerateArticlesAsync(_apiBaseUrl, _p2Key, request, ct);
	}

	public async Task<List<NewspaperArticle>> GenerateArticlesAsync(string apiBaseUrl, string p2Key, GenerateArticlesRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return new List<NewspaperArticle>();
		}
		int requestedCount = Math.Clamp(request.Context?.Count ?? 1, 1, 2);
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureHeadlineEditorNpcIdAsync(apiBaseUrl, p2Key, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				string prompt = BuildArticleGenerationPrompt(request, requestedCount);
				TownProfile townProfile = ResolveActiveTownProfile();
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = townProfile.NewspaperDeskName,
						SenderMessage = prompt,
						GameStateInfo = BuildArticleGenerationStateInfo(request.Context)
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				DateTime sentUtc = DateTime.UtcNow;
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				RememberUsedNewspaperReply(TryExtractLatestMessage(body));
				List<NewspaperArticle> immediate = ParseGeneratedArticlesPayload(body, requestedCount);
				if (immediate.Count > 0)
				{
					return immediate;
				}
				string immediateMessage = TryExtractLatestMessage(body);
				List<NewspaperArticle> immediateFromMessage = ParseGeneratedArticlesPayload(immediateMessage, requestedCount);
				if (immediateFromMessage.Count > 0)
				{
					return immediateFromMessage;
				}
				string text = ((!IsDesktopGameScopedActive) ? (await WaitForNewspaperReplyAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, sentUtc, ct, (string m) => ParseGeneratedArticlesPayload(m, requestedCount).Count > 0)) : (await WaitForScopedReplyMessageAsync(npcId, sentUtc, ct, (string m) => ParseGeneratedArticlesPayload(m, requestedCount).Count > 0)));
				string reply = text;
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log($"[Player2Client] GenerateArticlesAsync attempt {attempt} wait returned {((reply == null) ? "null" : $"len={reply.Length}")}", (LogLevel)0);
				}
				List<NewspaperArticle> scopedArticles = ParseGeneratedArticlesPayload(reply, requestedCount);
				if (scopedArticles.Count > 0)
				{
					return scopedArticles;
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				IMonitor? monitor2 = _monitor;
				if (monitor2 != null)
				{
					monitor2.Log($"[Player2Client] GenerateArticlesAsync attempt {attempt} npc-missing (status {(int?)ex.StatusCode}); respawning editor", (LogLevel)0);
				}
				_headlineEditorNpcId = null;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor3 = _monitor;
				if (monitor3 != null)
				{
					monitor3.Log("[Player2Client] GenerateArticlesAsync EXCEPTION: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)0);
				}
				break;
			}
		}
		IMonitor? monitor4 = _monitor;
		if (monitor4 != null)
		{
			monitor4.Log($"[Player2Client] GenerateArticlesAsync exhausted attempts, returning 0 articles (requested={requestedCount})", (LogLevel)0);
		}
		return new List<NewspaperArticle>();
	}

	public async Task<List<string>> GenerateMarketOutlookHintsAsync(GenerateMarketOutlookRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(_apiBaseUrl) || string.IsNullOrWhiteSpace(_p2Key))
		{
			return new List<string>();
		}
		return await GenerateMarketOutlookHintsAsync(_apiBaseUrl, _p2Key, request, ct);
	}

	public async Task<List<string>> GenerateMarketOutlookHintsAsync(string apiBaseUrl, string p2Key, GenerateMarketOutlookRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return new List<string>();
		}
		int requestedCount = Math.Clamp(request.Context?.Count ?? 2, 1, 3);
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureHeadlineEditorNpcIdAsync(apiBaseUrl, p2Key, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				string prompt = BuildMarketOutlookPrompt(request, requestedCount);
				TownProfile townProfile = ResolveActiveTownProfile();
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = townProfile.NewspaperDeskName,
						SenderMessage = prompt,
						GameStateInfo = BuildMarketOutlookStateInfo(request.Context)
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				DateTime sentUtc = DateTime.UtcNow;
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				RememberUsedNewspaperReply(TryExtractLatestMessage(body));
				List<string> immediate = ParseMarketOutlookPayload(body, requestedCount);
				if (immediate.Count > 0)
				{
					return immediate;
				}
				string immediateMessage = TryExtractLatestMessage(body);
				List<string> immediateFromMessage = ParseMarketOutlookPayload(immediateMessage, requestedCount);
				if (immediateFromMessage.Count > 0)
				{
					return immediateFromMessage;
				}
				string text = ((!IsDesktopGameScopedActive) ? (await WaitForNewspaperReplyAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, sentUtc, ct, (string m) => ParseMarketOutlookPayload(m, requestedCount).Count > 0)) : (await WaitForScopedReplyMessageAsync(npcId, sentUtc, ct, (string m) => ParseMarketOutlookPayload(m, requestedCount).Count > 0)));
				string reply = text;
				List<string> scopedOutlook = ParseMarketOutlookPayload(reply, requestedCount);
				if (scopedOutlook.Count > 0)
				{
					return scopedOutlook;
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				_headlineEditorNpcId = null;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("[Player2Client] GenerateMarketOutlookHintsAsync EXCEPTION: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)0);
				}
				break;
			}
		}
		return new List<string>();
	}

	public async Task<RewrittenNewspaperEventArticle?> TryRewriteNewspaperEventArticleAsync(RewriteNewspaperEventArticleRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(_apiBaseUrl) || string.IsNullOrWhiteSpace(_p2Key))
		{
			return null;
		}
		return await TryRewriteNewspaperEventArticleAsync(_apiBaseUrl, _p2Key, request, ct);
	}

	public async Task<RewrittenNewspaperEventArticle?> TryRewriteNewspaperEventArticleAsync(string apiBaseUrl, string p2Key, RewriteNewspaperEventArticleRequest request, CancellationToken ct)
	{
		if (string.IsNullOrWhiteSpace(apiBaseUrl) || string.IsNullOrWhiteSpace(p2Key))
		{
			return null;
		}
		for (int attempt = 0; attempt < 2; attempt++)
		{
			try
			{
				string npcId = await EnsureHeadlineEditorNpcIdAsync(apiBaseUrl, p2Key, ct);
				string previousHistoryMessage = await TryGetLatestNpcMessageFromHistoryAsync(apiBaseUrl, p2Key, npcId, ct);
				string prompt = BuildEventArticleRewritePrompt(request);
				TownProfile townProfile = ResolveActiveTownProfile();
				using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/" + Uri.EscapeDataString(npcId) + "/chat"), method: HttpMethod.Post)
				{
					Content = new StringContent(JsonSerializer.Serialize(new NpcChatRequest
					{
						SenderName = townProfile.NewspaperDeskName,
						SenderMessage = prompt,
						GameStateInfo = BuildEventArticleRewriteStateInfo(request.Context)
					}, _jsonOptions), Encoding.UTF8, "application/json")
				};
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				DateTime sentUtc = DateTime.UtcNow;
				using HttpResponseMessage res = await _http.SendAsync(msg, ct);
				string body = await res.Content.ReadAsStringAsync(ct);
				res.EnsureSuccessStatusCode();
				string immediateMessage = TryExtractLatestMessage(body);
				RememberUsedNewspaperReply(immediateMessage);
				RewrittenNewspaperEventArticle immediateFromMessage = ParseRewrittenEventArticlePayload(immediateMessage);
				if (immediateFromMessage != null)
				{
					return immediateFromMessage;
				}
				RewrittenNewspaperEventArticle immediate = ParseRewrittenEventArticlePayload(body);
				if (immediate != null)
				{
					return immediate;
				}
				string text = ((!IsDesktopGameScopedActive) ? (await WaitForNewspaperReplyAsync(apiBaseUrl, p2Key, npcId, previousHistoryMessage, sentUtc, ct, (string m) => ParseRewrittenEventArticlePayload(m) != null)) : (await WaitForScopedReplyMessageAsync(npcId, sentUtc, ct, (string m) => ParseRewrittenEventArticlePayload(m) != null)));
				string reply = text;
				RewrittenNewspaperEventArticle scopedRewrite = ParseRewrittenEventArticlePayload(reply);
				if (scopedRewrite != null)
				{
					return scopedRewrite;
				}
			}
			catch (HttpRequestException ex) when (attempt == 0 && IsNpcMissing(ex))
			{
				_headlineEditorNpcId = null;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("[Player2Client] TryRewriteNewspaperEventArticleAsync EXCEPTION: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)0);
				}
				break;
			}
		}
		return null;
	}

	public async Task<List<NewspaperArticle>> GenerateArticlesWithChatAsync(OpenRouterClient chat, GenerateArticlesRequest request, CancellationToken ct)
	{
		int requestedCount = Math.Clamp(request.Context?.Count ?? 1, 1, 2);
		return ParseGeneratedArticlesPayload(NormalizeChatJsonReply(await chat.ChatCompletionAsync(BuildEditorChatMessages(BuildArticleGenerationPrompt(request, requestedCount), BuildArticleGenerationStateInfo(request.Context)), ct)), requestedCount);
	}

	public async Task<List<string>> GenerateMarketOutlookHintsWithChatAsync(OpenRouterClient chat, GenerateMarketOutlookRequest request, CancellationToken ct)
	{
		int requestedCount = Math.Clamp(request.Context?.Count ?? 2, 1, 3);
		return (from line in ParseMarketOutlookPayload(StripMarkdownEmphasis(await chat.ChatCompletionAsync(BuildEditorChatMessages(BuildMarketOutlookPrompt(request, requestedCount), BuildMarketOutlookStateInfo(request.Context)), ct)), requestedCount)
			where !LooksLikeRawJsonOrCode(line)
			select line).ToList();
	}

	public async Task<RewrittenNewspaperEventArticle?> TryRewriteNewspaperEventArticleWithChatAsync(OpenRouterClient chat, RewriteNewspaperEventArticleRequest request, CancellationToken ct)
	{
		RewrittenNewspaperEventArticle rewritten = ParseRewrittenEventArticlePayload(NormalizeChatJsonReply(await chat.ChatCompletionAsync(BuildEditorChatMessages(BuildEventArticleRewritePrompt(request), BuildEventArticleRewriteStateInfo(request.Context)), ct)));
		return (rewritten == null || LooksLikeRawJsonOrCode(rewritten.Title) || LooksLikeRawJsonOrCode(rewritten.Content)) ? null : rewritten;
	}

	private static string? StripMarkdownEmphasis(string? reply)
	{
		return reply?.Replace("**", string.Empty, StringComparison.Ordinal);
	}

	internal static string StripHeadlineMarkup(string headline)
	{
		return StripMarkdownEmphasis(headline).Replace("__", string.Empty, StringComparison.Ordinal).Trim().TrimStart('#')
			.Trim('*', '_')
			.Trim();
	}

	private static string? NormalizeChatJsonReply(string? reply)
	{
		return StripMarkdownEmphasis(reply)?.Replace('\r', ' ').Replace('\n', ' ');
	}

	private static bool LooksLikeRawJsonOrCode(string? text)
	{
		string text2 = (text ?? string.Empty).Trim();
		return text2.StartsWith("```", StringComparison.Ordinal) || text2.StartsWith("{", StringComparison.Ordinal) || text2.StartsWith("[", StringComparison.Ordinal) || text2.Contains("\":", StringComparison.Ordinal);
	}

	private static List<(string Role, string Content)> BuildEditorChatMessages(string prompt, string stateInfo)
	{
		TownProfile townProfile = ResolveActiveTownProfile();
		return new List<(string, string)>
		{
			("system", $"You are {townProfile.NewspaperEditorName}, editor of {townProfile.NewspaperTitle}. Follow each request exactly and reply only in the format it asks for."),
			("user", prompt + "\nGame state: " + stateInfo)
		};
	}

	private static string BuildArticleGenerationPrompt(GenerateArticlesRequest request, int count)
	{
		string value = request.Context?.Season ?? "spring";
		int value2 = request.Context?.Day ?? 1;
		int value3 = request.Context?.Year ?? 1;
		List<string> source = request.Context?.Facts ?? new List<string>();
		string value4 = string.Join(" ", source.Take(count).Select((string fact, int index) => $"Fact {index + 1}: {fact}"));
		string value5 = I18n.BuildPromptLanguageInstruction();
		TownProfile townProfile = ResolveActiveTownProfile();
		if (!string.IsNullOrWhiteSpace(request.Context?.OpinionOn))
		{
			return $"You are the editor of {townProfile.NewspaperTitle} in Stardew Valley, writing the short Editor's Corner opinion column for season {value}, day {value2}, year {value3}. Today's story: {request.Context.OpinionOn} {value5} " + "Share one warm, cozy small-town opinion, wish or bit of advice about this story. It is opinion, not news: state no new facts. Do not mention any name, place, number, date or event that is not in the story. Give the column its own title, not the story's. Title + content must fit within 140 characters total. For JSON responses, translate only string values. Never translate JSON keys. Return STRICT JSON only with this schema: {\"articles\":[{\"title\":\"...\",\"content\":\"...\",\"category\":\"community|market|social|nature\"}]}. No markdown, no prose outside JSON.";
		}
		return $"You are the editor of {townProfile.NewspaperTitle} in Stardew Valley. Write {count} short newspaper stories for season {value}, day {value2}, year {value3}, one per fact below, in the same order. {value4} {value5} " + "Each story reports its fact in newspaper style. Keep every name, date and number from the fact. Do not add names, places, numbers, dates, causes, quotes, reactions or events that are not in the fact. Write each story body as 2 to 4 sentences (about 200 to 350 characters): first the fact, then warm small-town flavor such as the season's mood, how the day may feel, or a gentle suggestion or well-wish. The flavor must not claim that anything else happened or will happen. Keep the fact's tense: something today, coming up or suggested has not happened yet, in the title too. Keep the title short. For JSON responses, translate only string values. Never translate JSON keys. Return STRICT JSON only with this schema: {\"articles\":[{\"title\":\"...\",\"content\":\"...\",\"category\":\"community|market|social|nature\"}]}. No markdown, no prose outside JSON.";
	}

	private static string BuildArticleGenerationStateInfo(ArticleGenerationContext? context)
	{
		if (context == null)
		{
			return "article_generation";
		}
		return $"article_generation: season={context.Season}, day={context.Day}, year={context.Year}";
	}

	private static string BuildMarketOutlookPrompt(GenerateMarketOutlookRequest request, int count)
	{
		MarketOutlookContext marketOutlookContext = request.Context ?? new MarketOutlookContext();
		string value = ((marketOutlookContext.MarketMovers.Count == 0) ? "(none)" : string.Join("; ", marketOutlookContext.MarketMovers.Take(8)));
		string value2 = ((marketOutlookContext.ActiveEvents.Count == 0) ? "(none)" : string.Join("; ", marketOutlookContext.ActiveEvents.Take(6)));
		string value3 = (string.IsNullOrWhiteSpace(marketOutlookContext.ScarcityLead) ? "(none)" : marketOutlookContext.ScarcityLead);
		string value4 = (string.IsNullOrWhiteSpace(marketOutlookContext.Season) ? "spring" : marketOutlookContext.Season);
		string value5 = (string.IsNullOrWhiteSpace(marketOutlookContext.Mode) ? "cozy_canon" : marketOutlookContext.Mode);
		string value6 = I18n.BuildPromptLanguageInstruction();
		TownProfile townProfile = ResolveActiveTownProfile();
		return $"You are the editor of {townProfile.NewspaperTitle} writing the Market Outlook section for Stardew Valley. Generate {count} concise outlook lines from these current game signals only. Season={value4}, Day={marketOutlookContext.Day}, Year={marketOutlookContext.Year}, Mode={value5}. Market movers: {value}. Scarcity signal: {value3}. Active events: {value2}. {value6} " + "Each line names the crop of one signal, restates it, and may suggest whether to sell now or hold. Mention no other crop, and no price, percentage, person, cause or event that is not in the signals, and do not predict prices. Keep each line under 95 characters. For JSON responses, translate only string values. Never translate JSON keys. Return STRICT JSON only with schema: {\"outlook\":[\"line 1\",\"line 2\"]}. No markdown, no prose outside JSON.";
	}

	private static string BuildMarketOutlookStateInfo(MarketOutlookContext? context)
	{
		if (context == null)
		{
			return "market_outlook_generation";
		}
		string value = (string.IsNullOrWhiteSpace(context.Mode) ? "cozy_canon" : context.Mode);
		return $"market_outlook_generation: season={context.Season}, day={context.Day}, year={context.Year}, mode={value}";
	}

	private static string BuildEventArticleRewritePrompt(RewriteNewspaperEventArticleRequest request)
	{
		NewspaperEventRewriteContext newspaperEventRewriteContext = request.Context ?? new NewspaperEventRewriteContext();
		string value = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.Season) ? "spring" : newspaperEventRewriteContext.Season);
		string value2 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.EventKind) ? "incident" : newspaperEventRewriteContext.EventKind.Trim());
		string value3 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.EventVisibility) ? "local" : newspaperEventRewriteContext.EventVisibility.Trim());
		string text = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.EventLocation) ? "(none)" : newspaperEventRewriteContext.EventLocation.Trim());
		string text2 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.SourceSummary) ? "(none)" : newspaperEventRewriteContext.SourceSummary.Trim());
		string text3 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.RequiredDayLabel) ? "(none)" : newspaperEventRewriteContext.RequiredDayLabel.Trim());
		string value4 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.OriginalTitle) ? "(none)" : newspaperEventRewriteContext.OriginalTitle.Trim());
		string value5 = (string.IsNullOrWhiteSpace(newspaperEventRewriteContext.OriginalContent) ? "(none)" : newspaperEventRewriteContext.OriginalContent.Trim());
		string value6 = I18n.BuildPromptLanguageInstruction();
		TownProfile townProfile = ResolveActiveTownProfile();
		string text4 = (string.Equals(text, "(none)", StringComparison.Ordinal) ? "Location is unspecified; do not invent one." : ("Location to preserve verbatim: " + text + "."));
		return $"You are the editor of {townProfile.NewspaperTitle} in Stardew Valley. Rewrite one event article for season {value}, day {newspaperEventRewriteContext.Day}, year {newspaperEventRewriteContext.Year}. {value6} " + "Style goal: immersive local-newspaper tone and grounded: 2 to 4 sentences, the event first, then warm flavor (mood, a gentle reminder or well-wish) that claims nothing else happened. Fact guardrail: DO NOT alter facts, timeline, participants, outcomes, or severity. Rewrite requirement: rewrite both title and body, and do not copy original draft wording except required fact strings. Do not invent names, places, numbers, causes, injuries, reactions, responders, or consequences: say only what the summary says. " + $"Event metadata: kind={value2}, event_day={newspaperEventRewriteContext.EventDay}, visibility={value3}, severity={newspaperEventRewriteContext.EventSeverity}. " + "Summary to preserve verbatim: " + text2 + ". Day label to preserve verbatim: " + text3 + ". " + text4 + " " + $"Original draft title: {value4}. Original draft content: {value5}. " + "Output must include the exact summary text and exact day label text in content. For JSON responses, translate only string values. Never translate JSON keys. Return STRICT JSON only with schema: {\"title\":\"...\",\"content\":\"...\"}. No markdown, no prose outside JSON.";
	}

	private static string BuildEventArticleRewriteStateInfo(NewspaperEventRewriteContext? context)
	{
		if (context == null)
		{
			return "event_article_rewrite";
		}
		return $"event_article_rewrite: season={context.Season}, day={context.Day}, year={context.Year}, event_day={context.EventDay}, kind={context.EventKind}, visibility={context.EventVisibility}, severity={context.EventSeverity}";
	}

	private List<NewspaperArticle> ParseGeneratedArticlesPayload(string? payload, int maxCount)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return new List<NewspaperArticle>();
		}
		List<string> list = BuildJsonCandidates(payload);
		foreach (string item in list)
		{
			if (!TryParseGeneratedArticlesJson(item, maxCount, out List<NewspaperArticle> articles) || articles.Count <= 0)
			{
				continue;
			}
			return articles;
		}
		return new List<NewspaperArticle>();
	}

	private List<string> ParseMarketOutlookPayload(string? payload, int maxCount)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return new List<string>();
		}
		List<string> list = BuildJsonCandidates(payload);
		foreach (string item in list)
		{
			if (!TryParseMarketOutlookJson(item, maxCount, out List<string> hints) || hints.Count <= 0)
			{
				continue;
			}
			return hints;
		}
		return ParseMarketOutlookPlainText(payload, maxCount);
	}

	private RewrittenNewspaperEventArticle? ParseRewrittenEventArticlePayload(string? payload)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return null;
		}
		List<string> list = BuildJsonCandidates(payload);
		foreach (string item in list)
		{
			if (TryParseRewrittenEventArticleJson(item, out RewrittenNewspaperEventArticle rewritten))
			{
				return rewritten;
			}
		}
		return ParseRewrittenEventArticlePlainText(payload);
	}

	private static List<string> BuildJsonCandidates(string payload)
	{
		string text = payload.Trim();
		List<string> list = new List<string> { text };
		if (text.StartsWith("<", StringComparison.Ordinal))
		{
			int num = text.IndexOf('>');
			if (num > 0 && num + 1 < text.Length)
			{
				string text2 = text;
				int num2 = num + 1;
				list.Add(text2.Substring(num2, text2.Length - num2).Trim());
			}
		}
		int num3 = text.IndexOf("```", StringComparison.Ordinal);
		if (num3 >= 0)
		{
			int num4 = text.IndexOf('\n', num3);
			if (num4 > num3)
			{
				int num5 = text.IndexOf("```", num4, StringComparison.Ordinal);
				if (num5 > num4)
				{
					int num2 = num4 + 1;
					list.Add(text.Substring(num2, num5 - num2).Trim());
				}
			}
		}
		int num6 = text.IndexOf('{');
		int num7 = text.LastIndexOf('}');
		if (num6 >= 0 && num7 > num6)
		{
			int num2 = num6;
			list.Add(text.Substring(num2, num7 + 1 - num2));
		}
		int num8 = text.IndexOf('[');
		int num9 = text.LastIndexOf(']');
		if (num8 >= 0 && num9 > num8)
		{
			int num2 = num8;
			list.Add(text.Substring(num2, num9 + 1 - num2));
		}
		return list.Where((string x) => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToList();
	}

	private bool TryParseMarketOutlookJson(string json, int maxCount, out List<string> hints)
	{
		hints = new List<string>();
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.ValueKind == JsonValueKind.Object)
			{
				JsonElement value2;
				JsonElement value3;
				JsonElement value4;
				if (TryGetPropertyCaseInsensitive(rootElement, "outlook", out var value))
				{
					AppendMarketOutlookItems(value, hints, maxCount);
				}
				else if (TryGetPropertyCaseInsensitive(rootElement, "hints", out value2))
				{
					AppendMarketOutlookItems(value2, hints, maxCount);
				}
				else if (TryGetPropertyCaseInsensitive(rootElement, "lines", out value3))
				{
					AppendMarketOutlookItems(value3, hints, maxCount);
				}
				else if (TryGetPropertyCaseInsensitive(rootElement, "message", out value4) && value4.ValueKind == JsonValueKind.String)
				{
					hints.AddRange(ParseMarketOutlookPlainText(value4.GetString(), maxCount));
				}
			}
			else if (rootElement.ValueKind == JsonValueKind.Array)
			{
				AppendMarketOutlookItems(rootElement, hints, maxCount);
			}
			if (hints.Count > maxCount)
			{
				hints = hints.Take(maxCount).ToList();
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private bool TryParseGeneratedArticlesJson(string json, int maxCount, out List<NewspaperArticle> articles)
	{
		articles = new List<NewspaperArticle>();
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement jsonElement;
			if (rootElement.ValueKind == JsonValueKind.Object && TryGetPropertyCaseInsensitive(rootElement, "articles", out var value) && value.ValueKind == JsonValueKind.Array)
			{
				jsonElement = value;
			}
			else
			{
				if (rootElement.ValueKind != JsonValueKind.Array)
				{
					return false;
				}
				jsonElement = rootElement;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (JsonElement item in jsonElement.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.Object || !TryGetStringProperty(item, "title", out string value2) || string.IsNullOrWhiteSpace(value2) || !TryGetStringProperty(item, "content", out string value3) || string.IsNullOrWhiteSpace(value3))
				{
					continue;
				}
				string text = (value2 ?? string.Empty).Trim();
				string text2 = (value3 ?? string.Empty).Trim();
				if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2) && hashSet.Add(text))
				{
					string category = (TryGetStringProperty(item, "category", out string value4) ? NormalizeArticleCategory(value4) : "community");
					articles.Add(new NewspaperArticle
					{
						Title = text,
						Content = text2,
						Category = category
					});
					if (articles.Count >= maxCount)
					{
						break;
					}
				}
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private bool TryParseRewrittenEventArticleJson(string json, out RewrittenNewspaperEventArticle rewritten)
	{
		rewritten = new RewrittenNewspaperEventArticle();
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement obj;
			JsonElement value2;
			if (rootElement.ValueKind == JsonValueKind.Object && TryGetPropertyCaseInsensitive(rootElement, "article", out var value) && value.ValueKind == JsonValueKind.Object)
			{
				obj = value;
			}
			else if (rootElement.ValueKind == JsonValueKind.Object && TryGetPropertyCaseInsensitive(rootElement, "rewrite", out value2) && value2.ValueKind == JsonValueKind.Object)
			{
				obj = value2;
			}
			else
			{
				if (rootElement.ValueKind != JsonValueKind.Object || !HasAnyStringProperty(rootElement, "title", "headline", "subject") || !HasAnyStringProperty(rootElement, "content", "body"))
				{
					return false;
				}
				obj = rootElement;
			}
			bool flag = TryGetFirstStringProperty(obj, out string value3, "title", "headline", "subject");
			bool flag2 = TryGetFirstStringProperty(obj, out string value4, "content", "body");
			if (!flag2 && TryGetFirstStringProperty(obj, out string value5, "message", "text") && IsLikelyBodyContent(value5, flag ? value3 : null))
			{
				flag2 = true;
				value4 = value5;
			}
			if (!flag2 || string.IsNullOrWhiteSpace(value4))
			{
				return false;
			}
			string title = (flag ? SanitizeRewrittenEventText(value3, 80) : string.Empty);
			string text = SanitizeRewrittenEventText(value4, 420);
			if (string.IsNullOrWhiteSpace(text))
			{
				return false;
			}
			rewritten = new RewrittenNewspaperEventArticle
			{
				Title = title,
				Content = text
			};
			return true;
		}
		catch
		{
			return false;
		}
	}

	private RewrittenNewspaperEventArticle? ParseRewrittenEventArticlePlainText(string payload)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return null;
		}
		string text = payload.Replace("\r", "\n", StringComparison.Ordinal);
		List<string> list = (from line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
			select line.Trim() into line
			where !string.IsNullOrWhiteSpace(line)
			select line).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		if (list.Count == 1 && LooksLikeJsonPayload(list[0]))
		{
			return null;
		}
		string text2 = null;
		string text3 = null;
		foreach (string item in list)
		{
			string value2;
			if (text2 == null && TryExtractLabeledValue(item, out string value, "title", "headline", "subject"))
			{
				text2 = value;
			}
			else if (text3 == null && TryExtractLabeledValue(item, out value2, "content", "body", "message", "text"))
			{
				text3 = value2;
			}
		}
		if (string.IsNullOrWhiteSpace(text2) && list.Count >= 2)
		{
			text2 = list[0];
		}
		if (string.IsNullOrWhiteSpace(text3) && list.Count >= 2)
		{
			text3 = string.Join(" ", list.Skip(1));
		}
		if (string.IsNullOrWhiteSpace(text3) && list.Count == 1)
		{
			text3 = list[0];
		}
		if (string.IsNullOrWhiteSpace(text3) || !IsLikelyBodyContent(text3, text2))
		{
			return null;
		}
		string title = (string.IsNullOrWhiteSpace(text2) ? string.Empty : SanitizeRewrittenEventText(text2, 80));
		string text4 = SanitizeRewrittenEventText(text3, 420);
		if (string.IsNullOrWhiteSpace(text4))
		{
			return null;
		}
		return new RewrittenNewspaperEventArticle
		{
			Title = title,
			Content = text4
		};
	}

	private static void AppendMarketOutlookItems(JsonElement source, List<string> output, int maxCount)
	{
		if (output.Count >= maxCount)
		{
			return;
		}
		if (source.ValueKind == JsonValueKind.String)
		{
			string text = SanitizeMarketOutlookLine(source.GetString());
			if (!string.IsNullOrWhiteSpace(text) && !output.Contains(text, StringComparer.OrdinalIgnoreCase))
			{
				output.Add(text);
			}
		}
		else
		{
			if (source.ValueKind != JsonValueKind.Array)
			{
				return;
			}
			foreach (JsonElement item in source.EnumerateArray())
			{
				if (output.Count >= maxCount)
				{
					break;
				}
				string text2 = ((item.ValueKind == JsonValueKind.String) ? SanitizeMarketOutlookLine(item.GetString()) : null);
				if (!string.IsNullOrWhiteSpace(text2) && !output.Contains(text2, StringComparer.OrdinalIgnoreCase))
				{
					output.Add(text2);
				}
			}
		}
	}

	private static List<string> ParseMarketOutlookPlainText(string? payload, int maxCount)
	{
		if (string.IsNullOrWhiteSpace(payload))
		{
			return new List<string>();
		}
		string text = payload.Replace("\r", "\n", StringComparison.Ordinal);
		string[] array = text.Split(new char[3] { '\n', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
		List<string> list = new List<string>();
		string[] array2 = array;
		foreach (string raw in array2)
		{
			if (list.Count >= maxCount)
			{
				break;
			}
			string text2 = SanitizeMarketOutlookLine(raw);
			if (!string.IsNullOrWhiteSpace(text2) && !list.Contains(text2, StringComparer.OrdinalIgnoreCase))
			{
				list.Add(text2);
			}
		}
		if (list.Count == 0)
		{
			string text3 = SanitizeMarketOutlookLine(payload);
			if (!string.IsNullOrWhiteSpace(text3))
			{
				list.Add(text3);
			}
		}
		return list.Take(maxCount).ToList();
	}

	private static string? SanitizeMarketOutlookLine(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		string text = raw.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim()
			.Trim('"')
			.Trim('\'')
			.Trim();
		if (text.StartsWith("- ", StringComparison.Ordinal))
		{
			string text2 = text;
			text = text2.Substring(2, text2.Length - 2).Trim();
		}
		if (text.Length > 120)
		{
			text = text.Substring(0, 117).TrimEnd() + "...";
		}
		if (!text.Any(char.IsLetter))
		{
			return null;
		}
		return string.IsNullOrWhiteSpace(text) ? null : text;
	}

	private static string SanitizeRewrittenEventText(string? raw, int maxLength)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return string.Empty;
		}
		string text = raw.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim()
			.Trim('"')
			.Trim('\'')
			.Trim();
		while (text.Contains("  ", StringComparison.Ordinal))
		{
			text = text.Replace("  ", " ", StringComparison.Ordinal);
		}
		if (text.Length > maxLength)
		{
			text = text.Substring(0, maxLength - 3).TrimEnd() + "...";
		}
		return text;
	}

	private static bool TryGetStringProperty(JsonElement obj, string propertyName, out string value)
	{
		value = string.Empty;
		if (!TryGetPropertyCaseInsensitive(obj, propertyName, out var value2))
		{
			return false;
		}
		if (value2.ValueKind != JsonValueKind.String)
		{
			return false;
		}
		value = value2.GetString() ?? string.Empty;
		return true;
	}

	private static bool TryGetPropertyCaseInsensitive(JsonElement obj, string propertyName, out JsonElement value)
	{
		foreach (JsonProperty item in obj.EnumerateObject())
		{
			if (item.Name.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
			{
				value = item.Value;
				return true;
			}
		}
		value = default;
		return false;
	}

	private static bool HasAnyStringProperty(JsonElement obj, params string[] propertyNames)
	{
		foreach (string propertyName in propertyNames)
		{
			if (TryGetStringProperty(obj, propertyName, out string value) && !string.IsNullOrWhiteSpace(value))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TryGetFirstStringProperty(JsonElement obj, out string value, params string[] propertyNames)
	{
		value = string.Empty;
		foreach (string propertyName in propertyNames)
		{
			if (TryGetStringProperty(obj, propertyName, out string value2) && !string.IsNullOrWhiteSpace(value2))
			{
				value = value2;
				return true;
			}
		}
		return false;
	}

	private static bool TryExtractLabeledValue(string line, out string value, params string[] labels)
	{
		value = string.Empty;
		if (string.IsNullOrWhiteSpace(line))
		{
			return false;
		}
		foreach (string text in labels)
		{
			string text2 = text + ":";
			if (line.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
			{
				int length = text2.Length;
				value = line.Substring(length, line.Length - length).Trim();
				return !string.IsNullOrWhiteSpace(value);
			}
		}
		return false;
	}

	private static bool IsLikelyBodyContent(string? candidate, string? title)
	{
		if (string.IsNullOrWhiteSpace(candidate))
		{
			return false;
		}
		string text = candidate.Trim();
		if (text.Length < 36)
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(title) && text.Equals(title.Trim(), StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		int num = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
		if (num < 7)
		{
			return false;
		}
		return text.Any((char ch) => (ch == '!' || ch == '.' || ch == '?') ? true : false) || num >= 12;
	}

	private static string NormalizeArticleCategory(string? category)
	{
		if (string.Equals(category, "market", StringComparison.OrdinalIgnoreCase))
		{
			return "market";
		}
		if (string.Equals(category, "social", StringComparison.OrdinalIgnoreCase))
		{
			return "social";
		}
		if (string.Equals(category, "nature", StringComparison.OrdinalIgnoreCase))
		{
			return "nature";
		}
		return "community";
	}

	public async Task<string?> ReadOneNpcResponseLineAsync(string apiBaseUrl, string p2Key, CancellationToken ct)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/responses"), method: HttpMethod.Get);
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		msg.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		using HttpResponseMessage res = await _http.SendAsync(msg, HttpCompletionOption.ResponseHeadersRead, ct);
		res.EnsureSuccessStatusCode();
		string result;
		await using (Stream stream = await res.Content.ReadAsStreamAsync(ct))
		{
			using StreamReader reader = new StreamReader(stream);
			while (true)
			{
				if (!reader.EndOfStream && !ct.IsCancellationRequested)
				{
					string line = await reader.ReadLineAsync().WaitAsync(ct);
					if (!string.IsNullOrWhiteSpace(line))
					{
						result = line;
						break;
					}
					continue;
				}
				result = null;
				break;
			}
		}
		return result;
	}

	public async Task StreamNpcResponsesAsync(string apiBaseUrl, string p2Key, Func<string, Task> onLine, CancellationToken ct, Func<Task>? onConnected = null)
	{
		using HttpRequestMessage msg = new HttpRequestMessage(requestUri: BuildNpcUrl(apiBaseUrl, "npcs/responses"), method: HttpMethod.Get);
		msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
		msg.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
		using HttpResponseMessage res = await _http.SendAsync(msg, HttpCompletionOption.ResponseHeadersRead, ct);
		res.EnsureSuccessStatusCode();
		if (onConnected != null)
		{
			await onConnected();
		}
		await using Stream stream = await res.Content.ReadAsStreamAsync(ct);
		using StreamReader reader = new StreamReader(stream);
		while (!reader.EndOfStream && !ct.IsCancellationRequested)
		{
			string line;
			try
			{
				line = await reader.ReadLineAsync().WaitAsync(ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			if (!string.IsNullOrWhiteSpace(line))
			{
				await onLine(line);
			}
		}
	}

	public async Task PollScopedNpcResponsesAsync(string apiBaseUrl, string p2Key, Func<string, Task> onLine, CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			try
			{
				string url = BuildNpcUrl(apiBaseUrl, "npcs/responses");
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					int num = Math.Min(6, p2Key.Length);
					int length = p2Key.Length;
					int num2 = length - num;
					monitor.Log("Scoped responses poll START: url=" + url + " key=..." + p2Key.Substring(num2, length - num2), (LogLevel)1);
				}
				using HttpRequestMessage msg = new HttpRequestMessage(HttpMethod.Get, url);
				msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", p2Key);
				msg.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
				using HttpResponseMessage res = await _longPollHttp.SendAsync(msg, HttpCompletionOption.ResponseHeadersRead, ct);
				if (!res.IsSuccessStatusCode)
				{
					string errBody = await res.Content.ReadAsStringAsync(ct);
					HttpStatusCode statusCode = res.StatusCode;
					if ((statusCode != HttpStatusCode.BadRequest && statusCode != HttpStatusCode.NotFound) || 1 == 0)
					{
						await BackoffAsync(TimeSpan.FromSeconds(2.0), ct);
						continue;
					}
					IMonitor? monitor2 = _monitor;
					if (monitor2 != null)
					{
						monitor2.Log($"Scoped responses poll got {(int)res.StatusCode}: {TrimForLog(errBody)}", (LogLevel)1);
					}
					await onLine("__ERR__Player2 scoped responses failed: " + (int)res.StatusCode + " " + TrimForLog(errBody));
					await BackoffAsync(TimeSpan.FromSeconds(5.0), ct);
					goto end_IL_01fb;
				}
				await using (Stream stream = await res.Content.ReadAsStreamAsync(ct))
				{
					using (StreamReader reader = new StreamReader(stream))
					{
						while (!reader.EndOfStream && !ct.IsCancellationRequested)
						{
							string line = await reader.ReadLineAsync().WaitAsync(ct);
							if (!string.IsNullOrWhiteSpace(line))
							{
								string trimmed = line.Trim();
								IMonitor? monitor3 = _monitor;
								if (monitor3 != null)
								{
									monitor3.Log("Scoped responses LINE: " + trimmed.Substring(0, Math.Min(120, trimmed.Length)), (LogLevel)1);
								}
								await onLine(trimmed);
							}
						}
						if (ct.IsCancellationRequested)
						{
							goto end_IL_0000;
						}
						IMonitor? monitor4 = _monitor;
						if (monitor4 != null)
						{
							monitor4.Log("Scoped responses stream ended; re-polling.", (LogLevel)1);
						}
						goto end_IL_0572;
						end_IL_0000:;
					}
					goto end_IL_01fb;
					end_IL_0572:;
				}
				continue;
				end_IL_01fb:;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				IMonitor? monitor5 = _monitor;
				if (monitor5 != null)
				{
					monitor5.Log("poll cancelled (ct)", (LogLevel)1);
				}
				break;
			}
			catch (Exception ex2)
			{
				IMonitor? monitor6 = _monitor;
				if (monitor6 != null)
				{
					monitor6.Log("Scoped responses poll exception: " + ex2.GetType().Name + ": " + ex2.Message, (LogLevel)1);
				}
				await BackoffAsync(TimeSpan.FromSeconds(2.0), ct);
			}
		}
	}

	private bool IsDesktopGameScopedChatRequest(HttpRequestMessage request)
	{
		Uri requestUri = request.RequestUri;
		return request.Method == HttpMethod.Post && (object)requestUri != null && !string.IsNullOrWhiteSpace(_desktopGameId) && (requestUri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || requestUri.Host.Equals("127.0.0.1", StringComparison.Ordinal)) && requestUri.AbsolutePath.Contains("/npc/games/", StringComparison.OrdinalIgnoreCase) && requestUri.AbsolutePath.EndsWith("/chat", StringComparison.OrdinalIgnoreCase);
	}

	private void NoteDesktopChatDropped()
	{
		if (Interlocked.Increment(ref _consecutiveDroppedDesktopChats) >= 2)
		{
			Interlocked.Exchange(ref _consecutiveDroppedDesktopChats, 0);
			DesktopChatWorkerLost?.Invoke();
		}
	}

	private static async Task BackoffAsync(TimeSpan delay, CancellationToken ct)
	{
		try
		{
			await Task.Delay(delay, ct);
		}
		catch (OperationCanceledException)
		{
		}
	}
}
