using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewModdingAPI;

namespace StardewLivingRPG.Systems;

public sealed class DailyTickService
{
	private static readonly string[] ExpiringFactPrefixes = new string[5] { "ambient:applied:", "auto:cadence:", "memory:fact:", "pair_emotion:", "interest:" };

	private const int ExpiringFactKeepDays = 7;

	private const int NewspaperIssueKeepDays = 28;

	private readonly IMonitor _monitor;

	private readonly ModConfig _config;

	public DailyTickService(IMonitor monitor, ModConfig config)
	{
		_monitor = monitor;
		_config = config;
	}

	public void Run(SaveState state)
	{
		state.ApplyConfig(_config);
		state.Telemetry.Daily.WorldMutations++;
		int factCutoffDay = state.Calendar.Day - 7;
		List<string> list = (from fact in state.Facts.Facts
			where fact.Value.SetDay < factCutoffDay && ExpiringFactPrefixes.Any((string prefix) => fact.Key.StartsWith(prefix, StringComparison.Ordinal))
			select fact.Key).ToList();
		foreach (string item in list)
		{
			state.Facts.Facts.Remove(item);
		}
		int issueCutoffDay = state.Calendar.Day - 28;
		int num = state.Newspaper.Issues.RemoveAll((NewspaperIssue issue) => issue.Day < issueCutoffDay);
		if (list.Count > 0 || num > 0)
		{
			_monitor.Log($"Pruned {list.Count} expired counter facts and {num} old newspaper issues.", (LogLevel)0);
		}
		_monitor.Log("DailyTickService.Run executed (scaffold).", (LogLevel)0);
	}
}
