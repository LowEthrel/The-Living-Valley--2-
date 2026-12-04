using System;

namespace StardewLivingRPG.Integrations;

public sealed class OpenRouterHttpException : InvalidOperationException
{
	public int? StatusCode { get; }

	public string BodyExcerpt { get; }

	public int? RetryAfterSeconds { get; }

	public bool IsDailyQuotaExhausted
	{
		get
		{
			int result;
			if (StatusCode == 429)
			{
				string bodyExcerpt = BodyExcerpt;
				result = (((bodyExcerpt != null && bodyExcerpt.Contains("free-models-per-day", StringComparison.OrdinalIgnoreCase)) || Message.Contains("free-models-per-day", StringComparison.OrdinalIgnoreCase)) ? 1 : 0);
			}
			else
			{
				result = 0;
			}
			return (byte)result != 0;
		}
	}

	public OpenRouterHttpException(string message, int? statusCode = null, string bodyExcerpt = "", int? retryAfterSeconds = null, Exception? innerException = null)
		: base(message, innerException)
	{
		StatusCode = statusCode;
		BodyExcerpt = bodyExcerpt ?? string.Empty;
		RetryAfterSeconds = retryAfterSeconds;
	}
}
