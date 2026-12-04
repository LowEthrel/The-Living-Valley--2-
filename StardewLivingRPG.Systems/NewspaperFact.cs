namespace StardewLivingRPG.Systems;

public sealed class NewspaperFact
{
	public string Title { get; set; } = "";

	public string Content { get; set; } = "";

	public string Category { get; set; } = "community";

	public string Kind { get; set; } = "calendar";

	public bool IsToday { get; set; }
}
