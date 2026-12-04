namespace StardewLivingRPG.State;

public sealed class PlayerChildProfile
{
	public string Name { get; set; } = string.Empty;

	public string AgeStage { get; set; } = "newborn";

	public int FirstObservedDay { get; set; }
}
