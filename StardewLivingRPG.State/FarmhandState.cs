using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class FarmhandState
{
	public Dictionary<string, FarmhandWorkerState> Workers { get; set; } = new Dictionary<string, FarmhandWorkerState>(StringComparer.OrdinalIgnoreCase);

	public int TotalWagesPaid { get; set; }

	public int DaysWorked { get; set; }
}
