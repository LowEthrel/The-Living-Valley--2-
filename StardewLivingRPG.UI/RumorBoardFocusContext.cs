namespace StardewLivingRPG.UI;

public sealed class RumorBoardFocusContext
{
	public string NpcName { get; }

	public string NpcDisplayName { get; }

	public RumorBoardFocusContext(string npcName, string npcDisplayName)
	{
		NpcName = (npcName ?? string.Empty).Trim();
		NpcDisplayName = (string.IsNullOrWhiteSpace(npcDisplayName) ? NpcName : npcDisplayName.Trim());
	}
}
