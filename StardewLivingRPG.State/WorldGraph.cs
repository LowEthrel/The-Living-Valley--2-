using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class WorldGraph
{
	public Dictionary<string, TopologyNode> Nodes { get; init; } = new Dictionary<string, TopologyNode>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, List<TopologyEdge>> AdjacencyBySource { get; init; } = new Dictionary<string, List<TopologyEdge>>(StringComparer.OrdinalIgnoreCase);
}
