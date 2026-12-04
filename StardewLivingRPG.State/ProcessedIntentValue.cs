namespace StardewLivingRPG.State;

public sealed class ProcessedIntentValue
{
	public int Day { get; set; }

	public string NpcId { get; set; } = string.Empty;

	public string Command { get; set; } = string.Empty;

	public string Status { get; set; } = "applied";
}
