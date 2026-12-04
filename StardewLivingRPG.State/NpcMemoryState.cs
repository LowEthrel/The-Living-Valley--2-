using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcMemoryState
{
	public Dictionary<string, NpcMemoryProfile> Profiles { get; set; } = new Dictionary<string, NpcMemoryProfile>(StringComparer.OrdinalIgnoreCase);
}
