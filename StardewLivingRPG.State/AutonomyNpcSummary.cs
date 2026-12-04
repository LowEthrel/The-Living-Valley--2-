namespace StardewLivingRPG.State;

public sealed class AutonomyNpcSummary
{
	public string NpcId { get; set; } = string.Empty;

	public int CompletedBlocks { get; set; }

	public int FailedBlocks { get; set; }

	public int Encounters { get; set; }

	public string LastStatus { get; set; } = "Idle";
}
