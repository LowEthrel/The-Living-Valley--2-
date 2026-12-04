using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcTownKnowledge
{
	public Dictionary<string, TownKnowledgeEntry> ByEventId { get; set; } = new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase);
}
