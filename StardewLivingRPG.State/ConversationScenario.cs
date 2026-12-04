using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class ConversationScenario
{
	public string Purpose { get; set; } = "check_in";

	public string OpenerStyle { get; set; } = "practical";

	public string PrimaryTopicTag { get; set; } = "check_in";

	public string ToneAtStart { get; set; } = "neutral";

	public string ToneTrend { get; set; } = "steady";

	public string ExitReason { get; set; } = "natural";

	public string ArcOutcome { get; set; } = "neutral_short_talk";

	public int MinimumTurnExchanges { get; set; } = 2;

	public int PlannedTurnCount { get; set; } = 4;

	public bool RequiresClosing { get; set; } = true;

	public ConversationAgeClass SpeakerAgeClass { get; set; } = ConversationAgeClass.Adult;

	public ConversationAgeClass ListenerAgeClass { get; set; } = ConversationAgeClass.Adult;

	public List<ConversationTurnPlan> Turns { get; set; } = new List<ConversationTurnPlan>();
}
