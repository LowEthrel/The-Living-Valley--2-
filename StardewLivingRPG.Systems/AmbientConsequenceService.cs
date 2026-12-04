using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class AmbientConsequenceService
{
	public IReadOnlyList<TownMemoryEvent> ReadRecentEvents(SaveState state, int maxAgeDays = 2, int minSeverity = 1, int maxCount = 24)
	{
		int currentDay = state.Calendar.Day;
		return (from ev in state.TownMemory.Events
			where ev != null && !string.IsNullOrWhiteSpace(ev.Kind) && !string.IsNullOrWhiteSpace(ev.Summary) && currentDay - ev.Day >= 0 && currentDay - ev.Day <= maxAgeDays && ev.Severity >= minSeverity
			orderby ev.Day descending, ev.Severity descending
			select ev).ThenBy((TownMemoryEvent ev) => ev.EventId, StringComparer.OrdinalIgnoreCase).Take(Math.Max(1, maxCount)).ToList();
	}

	public AmbientEventSignalSnapshot BuildSignalSnapshot(SaveState state, int maxAgeDays = 2, int minSeverity = 1, int maxCount = 24)
	{
		IReadOnlyList<TownMemoryEvent> readOnlyList = ReadRecentEvents(state, maxAgeDays, minSeverity, maxCount);
		AmbientEventSignalSnapshot ambientEventSignalSnapshot = new AmbientEventSignalSnapshot
		{
			CurrentDay = state.Calendar.Day,
			WindowDays = maxAgeDays,
			TotalEvents = readOnlyList.Count
		};
		foreach (TownMemoryEvent item in readOnlyList)
		{
			IncrementCounter(ambientEventSignalSnapshot.KindCounts, item.Kind);
			IncrementCounter(ambientEventSignalSnapshot.VisibilityCounts, item.Visibility);
			string[] array = item.Tags ?? Array.Empty<string>();
			foreach (string key in array)
			{
				IncrementCounter(ambientEventSignalSnapshot.TagCounts, key);
			}
		}
		return ambientEventSignalSnapshot;
	}

	private static void IncrementCounter(Dictionary<string, int> counters, string? key)
	{
		string key2 = (string.IsNullOrWhiteSpace(key) ? "(none)" : key.Trim().ToLowerInvariant());
		counters.TryGetValue(key2, out var value);
		counters[key2] = value + 1;
	}
}
