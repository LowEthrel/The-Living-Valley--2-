using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class RomanceProfileUpdateCommand
{
	public IReadOnlyDictionary<string, int> SignalDeltas { get; init; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public int TrustDelta { get; init; }

	public int SafetyDelta { get; init; }

	public string NextBeat { get; init; } = "warmth";

	public float Confidence { get; init; } = 1f;

	public string Evidence { get; init; } = string.Empty;
}
