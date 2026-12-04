using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NewspaperIssue
{
	public int Day { get; set; }

	public string Headline { get; set; } = string.Empty;

	public List<string> Sections { get; set; } = new List<string>();

	public List<string> PredictiveHints { get; set; } = new List<string>();

	public List<NewspaperMarketLine> MarketSections { get; set; } = new List<NewspaperMarketLine>();

	public List<NewspaperMarketLine> MarketHintFallbacks { get; set; } = new List<NewspaperMarketLine>();

	public List<NewspaperArticle> Articles { get; set; } = new List<NewspaperArticle>();
}
