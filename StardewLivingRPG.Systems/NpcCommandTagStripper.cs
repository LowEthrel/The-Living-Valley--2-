using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace StardewLivingRPG.Systems;

internal static class NpcCommandTagStripper
{
	private const string CommandNameAlternation = "propose_quest|adjust_reputation|shift_interest_influence|apply_market_modifier|spread_rumor|publish_rumor|publish_article|record_memory_fact|record_town_event|adjust_town_sentiment|update_romance_profile|propose_micro_date|adjust_npc_pair_emotion|record_social_incident|set_npc_pair_flag";

	private static readonly HashSet<string> KnownCommandNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"propose_quest", "adjust_reputation", "shift_interest_influence", "apply_market_modifier", "spread_rumor", "publish_rumor", "publish_article", "record_memory_fact", "record_town_event", "adjust_town_sentiment",
		"update_romance_profile", "propose_micro_date", "adjust_npc_pair_emotion", "record_social_incident", "set_npc_pair_flag"
	};

	private static readonly Regex InlineTagPattern = new Regex("<\\s*(?:propose_quest|adjust_reputation|shift_interest_influence|apply_market_modifier|spread_rumor|publish_rumor|publish_article|record_memory_fact|record_town_event|adjust_town_sentiment|update_romance_profile|propose_micro_date|adjust_npc_pair_emotion|record_social_incident|set_npc_pair_flag)\\b[^>]*?>.*?</\\s*(?:propose_quest|adjust_reputation|shift_interest_influence|apply_market_modifier|spread_rumor|publish_rumor|publish_article|record_memory_fact|record_town_event|adjust_town_sentiment|update_romance_profile|propose_micro_date|adjust_npc_pair_emotion|record_social_incident|set_npc_pair_flag)\\b[^>]*?>|<\\s*(?:propose_quest|adjust_reputation|shift_interest_influence|apply_market_modifier|spread_rumor|publish_rumor|publish_article|record_memory_fact|record_town_event|adjust_town_sentiment|update_romance_profile|propose_micro_date|adjust_npc_pair_emotion|record_social_incident|set_npc_pair_flag)\\b[^>]*?/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.CultureInvariant);

	private static readonly Regex EmotionTagResiduePattern = new Regex("<\\s*/\\s*emotion\\b[^>]*>|<\\s*emotion\\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly HashSet<string> CuratedEmoticonTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"=)", ":)", ":]", ":D", ";D", ";)", "=(", ":(", ":/", ":P",
		":3", ":O", "xD", "XD", "=D", "^_^", "o.O", "o_o", "T_T", ">.<",
		"._.", "<3", "</3"
	};

	private static readonly HashSet<char> EmoticonSymbolAlphabet = new HashSet<char>(":=;-()[]{}<>|^~*\\/_.,".ToCharArray());

	private static readonly Regex SymbolTokenPattern = new Regex("\\S+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	internal static string StripInlineNpcCommandTags(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		string text2 = InlineTagPattern.Replace(text, " ");
		text2 = StripWhitelistedJsonCommandBlocks(text2);
		text2 = StripEmotionAndEmoticonResidue(text2);
		return Regex.Replace(text2, "\\s{2,}", " ", RegexOptions.CultureInvariant).Trim();
	}

	private static string StripEmotionAndEmoticonResidue(string text)
	{
		string input = EmotionTagResiduePattern.Replace(text, " ");
		return SymbolTokenPattern.Replace(input, (Match match) => IsEmoticonToken(match.Value) ? string.Empty : match.Value);
	}

	private static bool IsEmoticonToken(string token)
	{
		if (CuratedEmoticonTokens.Contains(token))
		{
			return true;
		}
		if (token.Length < 2)
		{
			return false;
		}
		foreach (char item in token)
		{
			if (!EmoticonSymbolAlphabet.Contains(item))
			{
				return false;
			}
		}
		char c = token[0];
		foreach (char c2 in token)
		{
			if (c2 != c)
			{
				return true;
			}
		}
		return !".-,;:".Contains(c);
	}

	private static string StripWhitelistedJsonCommandBlocks(string text)
	{
		if (text.IndexOf('{') < 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		int num = 0;
		while (num < text.Length)
		{
			int num2 = text.IndexOf('{', num);
			if (num2 < 0)
			{
				stringBuilder.Append(text, num, text.Length - num);
				break;
			}
			int num3 = FindMatchingCloseBrace(text, num2);
			if (num3 < 0)
			{
				stringBuilder.Append(text, num, text.Length - num);
				break;
			}
			if (IsWhitelistedJsonCommandBlock(text.Substring(num2, num3 - num2 + 1)))
			{
				stringBuilder.Append(text, num, num2 - num);
				stringBuilder.Append(' ');
			}
			else
			{
				stringBuilder.Append(text, num, num3 + 1 - num);
			}
			num = num3 + 1;
		}
		return stringBuilder.ToString();
	}

	private static int FindMatchingCloseBrace(string text, int openIndex)
	{
		int num = 0;
		bool flag = false;
		bool flag2 = false;
		for (int i = openIndex; i < text.Length; i++)
		{
			char c = text[i];
			if (flag)
			{
				if (flag2)
				{
					flag2 = false;
					continue;
				}
				switch (c)
				{
				case '\\':
					flag2 = true;
					break;
				case '"':
					flag = false;
					break;
				}
				continue;
			}
			switch (c)
			{
			case '"':
				flag = true;
				break;
			case '{':
				num++;
				break;
			case '}':
				num--;
				if (num == 0)
				{
					return i;
				}
				break;
			}
		}
		return -1;
	}

	private static bool IsWhitelistedJsonCommandBlock(string candidate)
	{
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(candidate);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			if (jsonDocument.RootElement.TryGetProperty("player2_message", out var value) && value.ValueKind == JsonValueKind.String)
			{
				return false;
			}
			foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
			{
				if (KnownCommandNames.Contains(item.Name))
				{
					return true;
				}
				if (item.Value.ValueKind == JsonValueKind.String && KnownCommandNames.Contains(item.Value.GetString() ?? string.Empty))
				{
					return true;
				}
			}
			return false;
		}
		catch (JsonException)
		{
			return false;
		}
	}
}
