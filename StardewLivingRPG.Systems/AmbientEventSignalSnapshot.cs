using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class AmbientEventSignalSnapshot
{
	public int CurrentDay { get; set; }

	public int WindowDays { get; set; }

	public int TotalEvents { get; set; }

	public Dictionary<string, int> KindCounts { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> VisibilityCounts { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> TagCounts { get; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
}
