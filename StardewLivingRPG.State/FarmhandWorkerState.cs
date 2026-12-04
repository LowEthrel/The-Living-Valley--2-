using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class FarmhandWorkerState
{
	public string NpcId { get; set; } = string.Empty;

	public bool IsHired { get; set; }

	public int FarmingSkill { get; set; }

	public int RanchingSkill { get; set; }

	public int DailyWage { get; set; }

	public int DaysWorked { get; set; }

	public int HireDay { get; set; }

	public bool WasUnpaidYesterday { get; set; }

	public bool WagePendingMorning { get; set; }

	public bool HasPrepaidNextWorkday { get; set; }

	public bool IsPrepayLocked { get; set; }

	public bool WasOnDutyToday { get; set; }

	public bool CompletedWorkToday { get; set; }

	public List<FarmhandInventoryItem> HarvestInventory { get; set; } = new List<FarmhandInventoryItem>();
}
