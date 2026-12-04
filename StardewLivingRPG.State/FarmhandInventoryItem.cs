namespace StardewLivingRPG.State;

public sealed class FarmhandInventoryItem
{
	public string ItemId { get; set; } = string.Empty;

	public int Quality { get; set; }

	public int Stack { get; set; }
}
