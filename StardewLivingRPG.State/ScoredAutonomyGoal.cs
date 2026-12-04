namespace StardewLivingRPG.State;

public sealed class ScoredAutonomyGoal
{
	public string GoalType { get; init; } = string.Empty;

	public string TargetNpcId { get; init; } = string.Empty;

	public string TargetLocation { get; init; } = string.Empty;

	public string Reason { get; init; } = string.Empty;

	public string RejectReasonCode { get; init; } = string.Empty;

	public bool RequiresPublicFallback { get; init; }

	public float Score { get; init; }
}
