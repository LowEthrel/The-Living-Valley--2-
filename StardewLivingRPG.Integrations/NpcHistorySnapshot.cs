namespace StardewLivingRPG.Integrations;

public sealed class NpcHistorySnapshot
{
	public string? LatestMessage { get; set; }

	public string SnapshotHash { get; set; } = string.Empty;
}
