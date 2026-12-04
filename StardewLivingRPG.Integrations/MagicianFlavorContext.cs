using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class MagicianFlavorContext
{
	[JsonPropertyName("intent")]
	public string Intent { get; set; } = string.Empty;

	[JsonPropertyName("core_text")]
	public string CoreText { get; set; } = string.Empty;

	[JsonPropertyName("round_mode")]
	public string RoundMode { get; set; } = string.Empty;

	[JsonPropertyName("arc_stage_id")]
	public string ArcStageId { get; set; } = "street_smoke";

	[JsonPropertyName("play_style_tag")]
	public string PlayStyleTag { get; set; } = "steady";

	[JsonPropertyName("theatrical_mode")]
	public string TheatricalMode { get; set; } = "busker";

	[JsonPropertyName("reward_claimed_today")]
	public bool RewardClaimedToday { get; set; }

	[JsonPropertyName("is_bonus_round")]
	public bool IsBonusRound { get; set; }

	[JsonPropertyName("consecutive_wins")]
	public int ConsecutiveWins { get; set; }

	[JsonPropertyName("consecutive_losses")]
	public int ConsecutiveLosses { get; set; }

	[JsonPropertyName("attempts_used")]
	public int AttemptsUsed { get; set; }

	[JsonPropertyName("hints_used")]
	public int HintsUsed { get; set; }

	[JsonPropertyName("latest_headline")]
	public string LatestHeadline { get; set; } = string.Empty;

	[JsonPropertyName("recent_town_event_summary")]
	public string RecentTownEventSummary { get; set; } = string.Empty;
}
