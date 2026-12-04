using System;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Utils;

public static class TownEventTemporalHelper
{
	private static readonly Regex ClockTimePattern = new Regex("(?<!\\d)(?<hour>1[0-2]|0?[1-9])(?::(?<minute>[0-5]\\d))?\\s*(?<ampm>[AaPp]\\.?[Mm]\\.?)", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly string[] FutureCues = new string[10] { "later today", "later this", "later tonight", "tomorrow", "upcoming", "scheduled", "planned", "this afternoon", "this evening", "tonight" };

	public static bool IsUpcoming(TownMemoryEvent ev, int currentDay, int currentTimeOfDay)
	{
		if (ev.Day > currentDay)
		{
			return true;
		}
		if (ev.Day < currentDay)
		{
			return false;
		}
		int num = NormalizeTimeOfDay(currentTimeOfDay);
		string text = ev.Summary ?? string.Empty;
		if (TryExtractTimeOfDay(text, out var hhmm))
		{
			return hhmm > num + 10;
		}
		string text2 = text.ToLowerInvariant();
		if (text2.Contains("this afternoon", StringComparison.Ordinal) && num >= 1700)
		{
			return false;
		}
		if ((text2.Contains("this evening", StringComparison.Ordinal) || text2.Contains("tonight", StringComparison.Ordinal)) && num >= 2200)
		{
			return false;
		}
		return ContainsFutureCue(text);
	}

	public static string BuildTemporalLabel(TownMemoryEvent ev, int currentDay, int currentTimeOfDay)
	{
		if (ev.Day > currentDay)
		{
			int num = ev.Day - currentDay;
			return (num == 1) ? "tomorrow" : $"in {num} days";
		}
		if (ev.Day < currentDay)
		{
			int num2 = currentDay - ev.Day;
			return (num2 == 1) ? "yesterday" : $"{num2} days ago";
		}
		if (IsUpcoming(ev, currentDay, currentTimeOfDay))
		{
			if (TryExtractTimeOfDay(ev.Summary ?? string.Empty, out var hhmm))
			{
				return "later today (" + FormatClockTime(hhmm) + ")";
			}
			return "later today";
		}
		return "today";
	}

	private static bool TryExtractTimeOfDay(string text, out int hhmm)
	{
		hhmm = 0;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		Match match = ClockTimePattern.Match(text);
		if (!match.Success)
		{
			return false;
		}
		if (!int.TryParse(match.Groups["hour"].Value, out var result))
		{
			return false;
		}
		string s = (match.Groups["minute"].Success ? match.Groups["minute"].Value : "00");
		if (!int.TryParse(s, out var result2))
		{
			return false;
		}
		result2 = Math.Clamp(result2, 0, 59);
		string text2 = match.Groups["ampm"].Value.ToLowerInvariant();
		bool flag = text2.StartsWith("p", StringComparison.Ordinal);
		result = Math.Clamp(result, 1, 12);
		int num = result % 12;
		if (flag)
		{
			num += 12;
		}
		hhmm = num * 100 + result2;
		return true;
	}

	private static string FormatClockTime(int hhmm)
	{
		int num = NormalizeTimeOfDay(hhmm);
		int num2 = num / 100;
		int value = num % 100;
		string value2 = ((num2 >= 12) ? "PM" : "AM");
		int num3 = num2 % 12;
		if (num3 == 0)
		{
			num3 = 12;
		}
		return $"{num3}:{value:00} {value2}";
	}

	private static int NormalizeTimeOfDay(int hhmm)
	{
		int num = Math.Clamp(hhmm, 0, 2600);
		int num2 = num / 100;
		int value = num % 100;
		value = Math.Clamp(value, 0, 59);
		return num2 * 100 + value;
	}

	private static bool ContainsFutureCue(string summary)
	{
		if (string.IsNullOrWhiteSpace(summary))
		{
			return false;
		}
		string text = summary.ToLowerInvariant();
		string[] futureCues = FutureCues;
		foreach (string value in futureCues)
		{
			if (text.Contains(value, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
