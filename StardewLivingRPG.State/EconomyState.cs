using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class EconomyState
{
	public Dictionary<string, CropEconomyEntry> Crops { get; set; } = new Dictionary<string, CropEconomyEntry>();

	public List<MarketEventEntry> MarketEvents { get; set; } = new List<MarketEventEntry>();
}
