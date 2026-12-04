namespace StardewLivingRPG.State;

public sealed class NpcMemoryFact
{
	public string FactId { get; set; } = string.Empty;

	public string Category { get; set; } = "event";

	public string Text { get; set; } = string.Empty;

	public int Day { get; set; }

	public int Weight { get; set; } = 1;

	public int LastReferencedDay { get; set; }
}
