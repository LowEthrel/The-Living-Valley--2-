namespace StardewLivingRPG.Systems;

public sealed class QuestCompletionResult
{
	public bool Success { get; set; }

	public string Message { get; set; } = string.Empty;

	public int RewardGold { get; set; }
}
