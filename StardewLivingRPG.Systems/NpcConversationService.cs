using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class NpcConversationService
{
	public const int MinTurnDepth = 4;

	public const int MaxTurnDepth = 4;

	public const int DefaultDailyLimit = 3;

	public const int DefaultPairCooldownDays = 2;

	public int ResolveTurnDepth(string? mode, int configuredDepth)
	{
		if (configuredDepth > 0)
		{
			return Math.Clamp(configuredDepth, 4, 4);
		}
		string text = (mode ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		int result;
		if (text == "story_depth")
		{
			result = 3;
		}
		else
		{
			result = ((!(text == "living_chaos")) ? 2 : 4);
		}
		if (1 == 0)
		{
		}
		return result;
	}

	public int ResolveDailyLimit(int configuredLimit)
	{
		return (configuredLimit < 0) ? 3 : Math.Max(0, configuredLimit);
	}

	public int ResolvePairCooldownDays(int configuredCooldownDays)
	{
		return (configuredCooldownDays < 0) ? 2 : Math.Max(0, configuredCooldownDays);
	}

	public string BuildPairKey(string npcIdA, string npcIdB)
	{
		string text = (npcIdA ?? string.Empty).Trim().ToLowerInvariant();
		string text2 = (npcIdB ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return string.Empty;
		}
		return (string.Compare(text, text2, StringComparison.OrdinalIgnoreCase) <= 0) ? (text + "|" + text2) : (text2 + "|" + text);
	}

	public bool IsPairCoolingDown(IReadOnlyDictionary<string, int> lastConversationDayByPair, string pairKey, int currentDay, int cooldownDays)
	{
		if (cooldownDays <= 0 || string.IsNullOrWhiteSpace(pairKey))
		{
			return false;
		}
		if (!lastConversationDayByPair.TryGetValue(pairKey, out var value))
		{
			return false;
		}
		return currentDay - value < cooldownDays;
	}

	public static string NormalizeOverhearSnippet(string message, int maxChars = 110)
	{
		if (string.IsNullOrWhiteSpace(message))
		{
			return string.Empty;
		}
		string text = string.Join(" ", message.Trim().Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal)
			.Split(' ', StringSplitOptions.RemoveEmptyEntries));
		if (text.Length <= maxChars)
		{
			return text;
		}
		return text.Substring(0, Math.Max(1, maxChars - 3)) + "...";
	}
}
