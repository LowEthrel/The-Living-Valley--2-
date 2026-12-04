namespace StardewLivingRPG.State;

public sealed class RaceHistoryEntry
{
	public int Day { get; set; }

	public string Season { get; set; } = string.Empty;

	public int Year { get; set; }

	public int RaceNumber { get; set; }

	public string WinnerChickenId { get; set; } = string.Empty;

	public string WinnerName { get; set; } = string.Empty;

	public float WinnerOdds { get; set; }

	public bool PlayerWon { get; set; }
}
