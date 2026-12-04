using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class ArticleGenerationContext
{
	[JsonPropertyName("season")]
	public string Season { get; set; } = "spring";

	[JsonPropertyName("day")]
	public int Day { get; set; }

	[JsonPropertyName("year")]
	public int Year { get; set; } = 1;

	[JsonPropertyName("facts")]
	public List<string> Facts { get; set; } = new List<string>();

	[JsonPropertyName("opinion_on")]
	public string OpinionOn { get; set; } = string.Empty;

	[JsonPropertyName("count")]
	public int Count { get; set; } = 1;
}
