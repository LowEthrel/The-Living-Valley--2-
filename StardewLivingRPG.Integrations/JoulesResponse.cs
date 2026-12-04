using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class JoulesResponse
{
	[JsonPropertyName("joules")]
	public int Joules { get; set; }

	[JsonPropertyName("patron_tier")]
	public string PatronTier { get; set; } = string.Empty;

	[JsonPropertyName("user_id")]
	public string UserId { get; set; } = string.Empty;
}
