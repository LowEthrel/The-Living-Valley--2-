namespace StardewLivingRPG.Systems;

public enum MovementTickResult
{
	InProgress,
	Arrived,
	Stuck,
	WaitingForLoad,
	BlockComplete,
	HardLockYield
}
