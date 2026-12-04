namespace StardewLivingRPG.Systems;

public sealed class NpcAmbientBehaviorWeights
{
	public string Archetype { get; init; } = "civic";

	public int EventWeight { get; init; } = 2;

	public int MemoryWeight { get; init; } = 2;

	public int PublishWeight { get; init; } = 2;
}
