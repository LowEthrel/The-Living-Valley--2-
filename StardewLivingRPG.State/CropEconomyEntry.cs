using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class CropEconomyEntry
{
	public int BasePrice { get; set; }

	public int PriceToday { get; set; }

	public int PriceYesterday { get; set; }

	public int RollingSellVolume7D { get; set; }

	public float DemandFactor { get; set; } = 1f;

	public float SupplyPressureFactor { get; set; } = 1f;

	public float SentimentFactor { get; set; } = 1f;

	public float ScarcityBonus { get; set; } = 0f;

	public float TrendEma { get; set; } = 0f;

	public List<string> Flags { get; set; } = new List<string>();

	public List<int> PriceHistory7D { get; set; } = new List<int>();
}
