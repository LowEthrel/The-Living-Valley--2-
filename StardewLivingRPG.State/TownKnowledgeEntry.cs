namespace StardewLivingRPG.State;

public sealed class TownKnowledgeEntry
{
	public bool Knows { get; set; }

	public int LearnedDay { get; set; }

	public int MentionCount { get; set; }

	public int LastMentionDay { get; set; }

	public string Angle { get; set; } = "neutral";

	public string LearnedFromNpc { get; set; } = string.Empty;
}
