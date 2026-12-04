using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class ChickenRaceState
{
	public int RacesToday { get; set; }

	public int LastRaceDay { get; set; }

	public long TotalGoldWon { get; set; }

	public long TotalGoldLost { get; set; }

	public int RacesWon { get; set; }

	public int RacesEntered { get; set; }

	public List<PersistentChicken>? Roster { get; set; }

	public string? DailyFeaturedChickenId { get; set; }

	public int FormDay { get; set; }

	public string FormSeason { get; set; } = string.Empty;

	public int FormYear { get; set; }

	public List<DailyChickenForm>? DailyForms { get; set; }

	public List<RaceHistoryEntry>? RecentHistory { get; set; }
}
