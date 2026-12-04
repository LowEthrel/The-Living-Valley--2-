using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class MarketOutlookContext
{
	[JsonPropertyName("season")]
	public string Season { get; set; } = "spring";

	[JsonPropertyName("day")]
	public int Day { get; set; }

	[JsonPropertyName("year")]
	public int Year { get; set; } = 1;

	[JsonPropertyName("mode")]
	public string Mode { get; set; } = "cozy_canon";

	[JsonPropertyName("market_movers")]
	public List<string> MarketMovers { get; set; } = new List<string>();

	[JsonPropertyName("scarcity_lead")]
	public string ScarcityLead { get; set; } = string.Empty;

	[JsonPropertyName("active_events")]
	public List<string> ActiveEvents { get; set; } = new List<string>();

	[JsonPropertyName("count")]
	public int Count { get; set; } = 2;
}
