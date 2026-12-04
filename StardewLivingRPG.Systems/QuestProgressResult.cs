using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class QuestProgressResult
{
	public bool Exists { get; set; }

	public string QuestId { get; set; } = string.Empty;

	public QuestEntry? Quest { get; set; }

	public bool RequiresItems { get; set; }

	public int NeedCount { get; set; }

	public int HaveCount { get; set; }

	public bool IsReadyToComplete { get; set; }

	public static QuestProgressResult NotFound(string questId)
	{
		return new QuestProgressResult
		{
			Exists = false,
			QuestId = questId
		};
	}
}
