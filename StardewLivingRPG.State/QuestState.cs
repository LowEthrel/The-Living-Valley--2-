using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class QuestState
{
	public List<QuestEntry> Available { get; set; } = new List<QuestEntry>();

	public List<QuestEntry> Active { get; set; } = new List<QuestEntry>();

	public List<QuestEntry> Completed { get; set; } = new List<QuestEntry>();

	public List<QuestEntry> Failed { get; set; } = new List<QuestEntry>();
}
