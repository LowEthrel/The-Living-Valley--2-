namespace StardewLivingRPG.Systems;

public sealed class CropTrendEntry
{
	public string Crop { get; set; } = "";

	public int Today { get; set; }

	public float DeltaPct { get; set; }
}
