using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class DeviceAuthStartResponse
{
	[JsonPropertyName("device_code")]
	public string DeviceCode { get; set; } = string.Empty;

	[JsonPropertyName("user_code")]
	public string UserCode { get; set; } = string.Empty;

	[JsonPropertyName("verification_uri")]
	public string VerificationUri { get; set; } = string.Empty;

	[JsonPropertyName("verification_url")]
	public string VerificationUrl { get; set; } = string.Empty;

	[JsonPropertyName("expires_in")]
	public int ExpiresIn { get; set; } = 120;

	[JsonPropertyName("interval")]
	public int IntervalSeconds { get; set; } = 5;

	public string GetVerificationUrlOrFallback()
	{
		if (!string.IsNullOrWhiteSpace(VerificationUri))
		{
			return VerificationUri;
		}
		if (!string.IsNullOrWhiteSpace(VerificationUrl))
		{
			return VerificationUrl;
		}
		return "https://player2.game/login/device";
	}
}
