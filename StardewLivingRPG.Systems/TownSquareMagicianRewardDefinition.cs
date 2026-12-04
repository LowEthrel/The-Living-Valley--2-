namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRewardDefinition
{
	public string Id { get; set; } = string.Empty;

	public string QualifiedItemId { get; set; } = string.Empty;

	public string DisplayName { get; set; } = string.Empty;

	public int Stack { get; set; } = 1;

	public string Tier { get; set; } = "common";

	public int Weight { get; set; } = 1;

	public bool RequiresGrandUnlock { get; set; }
}
