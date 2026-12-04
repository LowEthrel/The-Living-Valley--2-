using System;
using System.Linq;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class PairEmotionService
{
	private readonly int _maxDeltaPerCommand;

	private readonly int _maxDeltaPerDayPerAxis;

	public PairEmotionService(int maxDeltaPerCommand, int maxDeltaPerDayPerAxis)
	{
		_maxDeltaPerCommand = Math.Max(1, maxDeltaPerCommand);
		_maxDeltaPerDayPerAxis = Math.Max(_maxDeltaPerCommand, maxDeltaPerDayPerAxis);
	}

	public static string BuildPairKey(string npcIdA, string npcIdB)
	{
		string text = (npcIdA ?? string.Empty).Trim().ToLowerInvariant();
		string text2 = (npcIdB ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return string.Empty;
		}
		return (string.Compare(text, text2, StringComparison.OrdinalIgnoreCase) <= 0) ? (text + "|" + text2) : (text2 + "|" + text);
	}

	public NpcPairEmotionEntry GetOrDefault(SaveState state, string npcIdA, string npcIdB)
	{
		NpcPairEmotionEntry value;
		return (state.Social.PairEmotions.TryGetValue(BuildPairKey(npcIdA, npcIdB), out value) && value != null) ? value : new NpcPairEmotionEntry();
	}

	public NpcPairEmotionEntry GetOrCreate(SaveState state, string npcIdA, string npcIdB)
	{
		string key = BuildPairKey(npcIdA, npcIdB);
		if (!state.Social.PairEmotions.TryGetValue(key, out NpcPairEmotionEntry value))
		{
			value = new NpcPairEmotionEntry();
			state.Social.PairEmotions[key] = value;
		}
		return value;
	}

	public bool TryAdjustAxis(SaveState state, string npcIdA, string npcIdB, string axis, int delta, out string reasonCode)
	{
		reasonCode = "ok";
		if (string.IsNullOrWhiteSpace(axis))
		{
			reasonCode = "axis_missing";
			return false;
		}
		if (delta < -_maxDeltaPerCommand || delta > _maxDeltaPerCommand)
		{
			reasonCode = "delta_out_of_bounds";
			return false;
		}
		string value = BuildPairKey(npcIdA, npcIdB);
		if (string.IsNullOrWhiteSpace(value))
		{
			reasonCode = "pair_missing";
			return false;
		}
		string text = $"pair_emotion:{state.Calendar.Day}:{value}:{axis.ToLowerInvariant()}:";
		int num = SumSignedDeltaFacts(state, text);
		if (Math.Abs(num + delta) > _maxDeltaPerDayPerAxis)
		{
			reasonCode = "daily_cap";
			return false;
		}
		NpcPairEmotionEntry orCreate = GetOrCreate(state, npcIdA, npcIdB);
		orCreate.EmotionAxes.TryGetValue(axis, out var value2);
		orCreate.EmotionAxes[axis] = Math.Clamp(value2 + delta, 0, 100);
		orCreate.LastInteractionDay = state.Calendar.Day;
		NpcPairEmotionEntry npcPairEmotionEntry = orCreate;
		int affinity = orCreate.Affinity;
		bool flag;
		switch (axis)
		{
		case "friendship":
		case "trust":
		case "admiration":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		npcPairEmotionEntry.Affinity = Math.Clamp(affinity + (flag ? delta : 0), -100, 100);
		NpcPairEmotionEntry npcPairEmotionEntry2 = orCreate;
		int tension = orCreate.Tension;
		switch (axis)
		{
		case "anger":
		case "jealousy":
		case "envy":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		npcPairEmotionEntry2.Tension = Math.Clamp(tension + (flag ? Math.Max(0, delta) : 0), 0, 100);
		orCreate.Avoidance = Math.Clamp(orCreate.Avoidance + ((axis == "anger" && delta > 0) ? delta : 0), 0, 100);
		orCreate.Familiarity = Math.Clamp(orCreate.Familiarity + 1, 0, 100);
		if (orCreate.Tension >= 60 && !orCreate.ActiveFlags.Contains("grudge", StringComparer.OrdinalIgnoreCase))
		{
			orCreate.ActiveFlags.Add("grudge");
		}
		if (orCreate.Familiarity >= 25 && !orCreate.ActiveFlags.Contains("frequent_visitors", StringComparer.OrdinalIgnoreCase))
		{
			orCreate.ActiveFlags.Add("frequent_visitors");
		}
		state.Facts.Facts[$"{text}{delta}:{Guid.NewGuid():N}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		return true;
	}

	public void Decay(SaveState state)
	{
		string[] array = state.Social.PairEmotions.Keys.ToArray();
		foreach (string key in array)
		{
			NpcPairEmotionEntry entry = state.Social.PairEmotions[key];
			if (entry == null)
			{
				continue;
			}
			string[] array2 = entry.EmotionAxes.Keys.ToArray();
			foreach (string text in array2)
			{
				int num = entry.EmotionAxes[text];
				if (1 == 0)
				{
				}
				int num2 = text switch
				{
					"anger" => 2, 
					"jealousy" => 1, 
					"envy" => 1, 
					"awkwardness" => 2, 
					_ => 0, 
				};
				if (1 == 0)
				{
				}
				int num3 = num2;
				entry.EmotionAxes[text] = Math.Max(0, num - num3);
			}
			entry.Tension = Math.Max(0, entry.Tension - 1);
			entry.Avoidance = Math.Max(0, entry.Avoidance - 1);
			entry.ActiveFlags = entry.ActiveFlags.Where((string flag) => !flag.Equals("grudge", StringComparison.OrdinalIgnoreCase) || entry.Tension >= 40).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
			if (entry.EmotionAxes.Values.All((int value) => value == 0) && entry.Affinity == 0 && entry.Tension == 0 && entry.Avoidance == 0 && state.Calendar.Day - entry.LastInteractionDay > 28)
			{
				state.Social.PairEmotions.Remove(key);
			}
		}
	}

	private static int SumSignedDeltaFacts(SaveState state, string prefix)
	{
		int num = 0;
		foreach (string key in state.Facts.Facts.Keys)
		{
			if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				string text = key;
				int length = prefix.Length;
				string text2 = text.Substring(length, text.Length - length);
				int num2 = text2.IndexOf(':');
				string s = ((num2 < 0) ? text2 : text2.Substring(0, num2));
				if (int.TryParse(s, out var result))
				{
					num += result;
				}
			}
		}
		return num;
	}
}
