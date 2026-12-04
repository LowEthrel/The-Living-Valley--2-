namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianFlavorRequest
{
	public int Day { get; set; }

	public string Intent { get; set; } = string.Empty;

	public string CoreText { get; set; } = string.Empty;

	public string RoundId { get; set; } = string.Empty;

	public string RoundMode { get; set; } = string.Empty;

	public bool RewardClaimedToday { get; set; }

	public bool IsBonusRound { get; set; }

	public bool SessionEnded { get; set; }

	public bool Solved { get; set; }

	public string ArcStageId { get; set; } = "street_smoke";

	public string PlayStyleTag { get; set; } = "steady";

	public string TheatricalMode { get; set; } = "street";

	public int AttemptsUsed { get; set; }

	public int HintsUsed { get; set; }

	public int ConsecutiveWins { get; set; }

	public int ConsecutiveLosses { get; set; }

	public string? LatestHeadline { get; set; }

	public string? RecentTownEventSummary { get; set; }
}
