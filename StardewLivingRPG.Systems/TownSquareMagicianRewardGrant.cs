namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRewardGrant
{
	public string RewardType { get; set; } = string.Empty;

	public string QualifiedItemId { get; set; } = string.Empty;

	public int Stack { get; set; } = 1;

	public string DisplayName { get; set; } = string.Empty;

	public int GoldAmount { get; set; }

	public string Tier { get; set; } = "common";
}
