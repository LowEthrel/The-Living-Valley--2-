namespace StardewLivingRPG.State;

public sealed class SaveConfig
{
	public string Mode { get; set; } = "cozy_canon";

	public float PriceFloorPct { get; set; } = 0.8f;

	public float PriceCeilingPct { get; set; } = 1.4f;

	public float DailyPriceDeltaCapPct { get; set; } = 0.1f;
}
