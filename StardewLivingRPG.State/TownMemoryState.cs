using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class TownMemoryState
{
	public List<TownMemoryEvent> Events { get; set; } = new List<TownMemoryEvent>();

	public Dictionary<string, NpcTownKnowledge> KnowledgeByNpc { get; set; } = new Dictionary<string, NpcTownKnowledge>(StringComparer.OrdinalIgnoreCase);

	public int LastPruneDay { get; set; }
}
