namespace StardewLivingRPG.State;

public sealed class RaceEvent
{
	public int TimeStep { get; set; }

	public string Type { get; set; } = string.Empty;

	public string TargetChickenId { get; set; } = string.Empty;
}
