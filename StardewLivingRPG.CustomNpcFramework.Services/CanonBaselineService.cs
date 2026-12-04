using System;
using System.Collections.Generic;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.CustomNpcFramework.Utilities;
using StardewModdingAPI;

namespace StardewLivingRPG.CustomNpcFramework.Services;

internal sealed class CanonBaselineService
{
	private readonly IModHelper _helper;

	private readonly IMonitor _monitor;

	public CanonBaselineFile Baseline { get; private set; } = new CanonBaselineFile();

	public HashSet<string> CanonNpcTokens { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> CanonLocationTokens { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public HashSet<string> TimelineAnchors { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public IReadOnlyList<string> ForbiddenClaimPatterns => Baseline.ForbiddenClaimPatterns;

	public CanonBaselineService(IModHelper helper, IMonitor monitor)
	{
		_helper = helper;
		_monitor = monitor;
	}

	public void Load()
	{
		CanonBaselineFile canonBaselineFile = _helper.Data.ReadJsonFile<CanonBaselineFile>("assets/tlv-custom-npc-canon-baseline.json");
		if (canonBaselineFile == null)
		{
			_monitor.Log("Could not load assets/tlv-custom-npc-canon-baseline.json. Falling back to empty canon baseline.", (LogLevel)3);
			canonBaselineFile = new CanonBaselineFile();
		}
		Baseline = canonBaselineFile;
		CanonNpcTokens.Clear();
		CanonLocationTokens.Clear();
		TimelineAnchors.Clear();
		foreach (string canonicalNpcName in Baseline.CanonicalNpcNames)
		{
			string text = TextTokenUtility.NormalizeToken(canonicalNpcName);
			if (!string.IsNullOrWhiteSpace(text))
			{
				CanonNpcTokens.Add(text);
			}
		}
		foreach (string canonicalLocationToken in Baseline.CanonicalLocationTokens)
		{
			string text2 = TextTokenUtility.NormalizeToken(canonicalLocationToken);
			if (!string.IsNullOrWhiteSpace(text2))
			{
				CanonLocationTokens.Add(text2);
			}
		}
		foreach (string allowedTimelineAnchor in Baseline.AllowedTimelineAnchors)
		{
			string text3 = TextTokenUtility.NormalizeToken(allowedTimelineAnchor);
			if (!string.IsNullOrWhiteSpace(text3))
			{
				TimelineAnchors.Add(text3);
			}
		}
		_monitor.Log($"Loaded TLV canon baseline v{Baseline.Version}: npcs={CanonNpcTokens.Count}, locations={CanonLocationTokens.Count}, timeline={TimelineAnchors.Count}.", (LogLevel)2);
	}
}
