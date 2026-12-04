using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcDailyPlan
{
	public string NpcId { get; set; } = string.Empty;

	public int Day { get; set; }

	public List<AutonomyPlanBlock> Blocks { get; set; } = new List<AutonomyPlanBlock>();
}
