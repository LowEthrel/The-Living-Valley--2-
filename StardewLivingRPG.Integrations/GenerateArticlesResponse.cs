using System.Collections.Generic;
using System.Text.Json.Serialization;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Integrations;

public sealed class GenerateArticlesResponse
{
	[JsonPropertyName("articles")]
	public List<NewspaperArticle> Articles { get; set; } = new List<NewspaperArticle>();
}
