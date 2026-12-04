using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class RewrittenNewspaperEventArticle
{
	[JsonPropertyName("title")]
	public string Title { get; set; } = string.Empty;

	[JsonPropertyName("content")]
	public string Content { get; set; } = string.Empty;
}
