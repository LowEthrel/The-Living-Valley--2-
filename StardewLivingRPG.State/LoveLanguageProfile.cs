using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class LoveLanguageProfile
{
	public Dictionary<string, int> Axes { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public int Trust { get; set; }

	public int Safety { get; set; }

	public string NextBeat { get; set; } = "warmth";

	public int LastUpdatedDay { get; set; }

	public List<RomanceSignalEntry> RecentSignals { get; set; } = new List<RomanceSignalEntry>();
}
