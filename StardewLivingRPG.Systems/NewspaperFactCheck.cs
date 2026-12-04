using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using StardewLivingRPG.Utils;

namespace StardewLivingRPG.Systems;

public static class NewspaperFactCheck
{
	private static readonly Regex DigitRunPattern = new Regex("\\d+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex LatinWordPattern = new Regex("[A-Za-z][A-Za-z']*", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	public static bool IsGrounded(string? text, string facts, IEnumerable<string> knownNames, bool checkCapitalizedWords)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		HashSet<string> factDigitRuns = (from m in DigitRunPattern.Matches(facts)
			select m.Value).ToHashSet(StringComparer.Ordinal);
		if (DigitRunPattern.Matches(text).Any((Match m) => !factDigitRuns.Contains(m.Value)))
		{
			return false;
		}
		foreach (string knownName in knownNames)
		{
			if (!string.IsNullOrWhiteSpace(knownName) && ContainsName(text, knownName) && !ContainsName(facts, knownName))
			{
				return false;
			}
		}
		if (checkCapitalizedWords && IsEnglish())
		{
			foreach (Match item in LatinWordPattern.Matches(text))
			{
				if (!char.IsUpper(item.Value[0]) || item.Value == "I" || IsSentenceStart(text, item.Index) || Regex.IsMatch(facts, "\\b" + Regex.Escape(item.Value) + "\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
				{
					continue;
				}
				return false;
			}
		}
		return true;
	}

	public static bool KeepsNamesAndNumbers(string text, string fact, IEnumerable<string> knownNames)
	{
		HashSet<string> textDigitRuns = (from m in DigitRunPattern.Matches(text)
			select m.Value).ToHashSet(StringComparer.Ordinal);
		if (DigitRunPattern.Matches(fact).Any((Match m) => !textDigitRuns.Contains(m.Value)))
		{
			return false;
		}
		return knownNames.All((string name) => string.IsNullOrWhiteSpace(name) || !ContainsName(fact, name) || ContainsName(text, name));
	}

	private static bool ContainsName(string text, string name)
	{
		if (name.Any((char ch) => ch >= '⺀'))
		{
			return text.Contains(name, StringComparison.Ordinal);
		}
		return Regex.IsMatch(text, "(?<![\\p{L}\\p{N}])" + Regex.Escape(name) + "(?![\\p{L}\\p{N}])", RegexOptions.CultureInvariant);
	}

	private static bool IsSentenceStart(string text, int index)
	{
		for (int num = index - 1; num >= 0; num--)
		{
			char c = text[num];
			bool flag = char.IsWhiteSpace(c);
			bool flag2 = flag;
			if (!flag2)
			{
				bool flag3;
				switch (c)
				{
				case '"':
				case '\'':
				case '(':
				case '‘':
				case '“':
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				flag2 = flag3;
			}
			if (!flag2)
			{
				bool flag3;
				switch (c)
				{
				case '!':
				case '.':
				case ':':
				case ';':
				case '?':
					flag3 = true;
					break;
				default:
					flag3 = false;
					break;
				}
				return flag3;
			}
		}
		return true;
	}

	private static bool IsEnglish()
	{
		return I18n.GetCurrentLocaleCode().StartsWith("en", StringComparison.OrdinalIgnoreCase);
	}
}
