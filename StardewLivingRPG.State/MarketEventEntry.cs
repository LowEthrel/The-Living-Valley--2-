namespace StardewLivingRPG.State;

public sealed class MarketEventEntry
{
	public string Id { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string Crop { get; set; } = string.Empty;

	public float DeltaPct { get; set; }

	public int StartDay { get; set; }

	public int EndDay { get; set; }
}
