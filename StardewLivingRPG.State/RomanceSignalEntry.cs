namespace StardewLivingRPG.State;

public sealed class RomanceSignalEntry
{
	public int Day { get; set; }

	public string Axis { get; set; } = string.Empty;

	public int Delta { get; set; }

	public float Confidence { get; set; }

	public string Evidence { get; set; } = string.Empty;
}
