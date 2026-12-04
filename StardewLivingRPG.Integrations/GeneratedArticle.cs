using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class GeneratedArticle
{
	[JsonPropertyName("title")]
	public string Title { get; set; } = string.Empty;

	[JsonPropertyName("content")]
	public string Content { get; set; } = string.Empty;

	[JsonPropertyName("category")]
	public string Category { get; set; } = "community";
}
