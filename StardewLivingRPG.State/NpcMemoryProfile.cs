using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcMemoryProfile
{
	public List<NpcMemoryFact> Facts { get; set; } = new List<NpcMemoryFact>();

	public List<ImportantMemoryEntry> ImportantMemories { get; set; } = new List<ImportantMemoryEntry>();

	public List<NpcMemoryTurn> RecentTurns { get; set; } = new List<NpcMemoryTurn>();

	public Dictionary<string, int> TopicCounters { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public int LastUpdatedDay { get; set; }
}
