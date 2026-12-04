namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRoundView
{
	public string RoundId { get; set; } = string.Empty;

	public string Mode { get; set; } = string.Empty;

	public string ModeLabel { get; set; } = string.Empty;

	public string Prompt { get; set; } = string.Empty;

	public string OpeningLine { get; set; } = string.Empty;

	public string RewardLabel { get; set; } = string.Empty;

	public int AttemptsUsed { get; set; }

	public int AttemptsRemaining { get; set; }

	public int MaxAttempts { get; set; }

	public bool SolvedToday { get; set; }

	public bool RewardClaimedToday { get; set; }

	public string LastFeedback { get; set; } = string.Empty;
}
