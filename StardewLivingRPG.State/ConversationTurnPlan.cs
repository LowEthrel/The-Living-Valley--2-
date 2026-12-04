namespace StardewLivingRPG.State;

public sealed class ConversationTurnPlan
{
	public int SequenceIndex { get; set; }

	public string SpeakerNpcId { get; set; } = string.Empty;

	public ConversationPhase Phase { get; set; } = ConversationPhase.Body;

	public string BeatType { get; set; } = string.Empty;

	public string Text { get; set; } = string.Empty;
}
