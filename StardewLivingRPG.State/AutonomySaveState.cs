using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class AutonomySaveState
{
	public Dictionary<string, AutonomyRuntimeState> RuntimeByNpc { get; set; } = new Dictionary<string, AutonomyRuntimeState>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> VisitCooldownByPairKey { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, int> LocationCooldownByNpcKey { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, AutonomyNpcSummary> RuntimeSummaries { get; set; } = new Dictionary<string, AutonomyNpcSummary>(StringComparer.OrdinalIgnoreCase);
}
