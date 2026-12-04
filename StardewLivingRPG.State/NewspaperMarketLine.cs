namespace StardewLivingRPG.State;

public sealed class NewspaperMarketLine
{
	public string TemplateId { get; set; } = string.Empty;

	public string CropKey { get; set; } = string.Empty;

	public int PriceToday { get; set; }

	public float DeltaPct { get; set; }
}
