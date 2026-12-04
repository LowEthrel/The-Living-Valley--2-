namespace StardewLivingRPG.State;

public sealed class MiniGameState
{
	public TownSquareMagicianState TownSquareMagician { get; set; } = new TownSquareMagicianState();

	public ChickenRaceState ChickenRace { get; set; } = new ChickenRaceState();
}
