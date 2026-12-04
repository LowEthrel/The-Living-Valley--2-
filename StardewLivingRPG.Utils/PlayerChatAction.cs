using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace StardewLivingRPG.Utils;

public static class PlayerChatAction
{
	private const string ActionBody = "(?<action>[^*\\s](?:[^*\\r\\n]{0,158}[^*\\s])?)";

	private static readonly Regex LeadingAction = new Regex("^\\s*\\*(?<action>[^*\\s](?:[^*\\r\\n]{0,158}[^*\\s])?)\\*\\s*", RegexOptions.CultureInvariant);

	private static readonly Regex LeadingTagsThenAction = new Regex("^(?<tags>(?:\\s*<[^<>\\r\\n]+>)*)\\s*\\*(?<action>[^*\\s](?:[^*\\r\\n]{0,158}[^*\\s])?)\\*\\s*", RegexOptions.CultureInvariant);

	private static readonly Regex TrailingAction = new Regex("(?<!\\S)\\*(?<action>[^*\\s](?:[^*\\r\\n]{0,158}[^*\\s])?)\\*\\s*$", RegexOptions.CultureInvariant);

	private static readonly Regex HasLetterOrDigit = new Regex("[\\p{L}\\p{N}]", RegexOptions.CultureInvariant);

	private static readonly (string Mood, string[] Stems)[] StageDirectionMoods = new (string, string[])[7]
	{
		("angry", new string[7] { "scowl", "glare", "huff", "rolls her eyes", "rolls his eyes", "rolls their eyes", "clenches" }),
		("sad", new string[7] { "sad", "sigh", "frown", "sniff", "tear", "pout", "slump" }),
		("worried", new string[9] { "nervous", "hesitat", "fidget", "steps back", "step back", "uneasy", "awkward", "winces", "bites" }),
		("blush", new string[4] { "blush", "flush", "bashful", "shy" }),
		("happy", new string[8] { "smil", "grin", "laugh", "chuckl", "beam", "giggl", "brighten", "lights up" }),
		("surprised", new string[6] { "gasp", "blink", "startle", "eyes widen", "wide-eyed", "jumps" }),
		("content", new string[5] { "nod", "wave", "hug", "relax", "warmly" })
	};

	public static string Compose(string? action, string? speech)
	{
		string text = (action ?? string.Empty).Trim().Trim('*').Trim();
		string text2 = (speech ?? string.Empty).Trim();
		if (text.Length == 0)
		{
			return text2;
		}
		return (text2.Length == 0) ? ("*" + text + "*") : ("*" + text + "* " + text2);
	}

	public static bool TrySplitLeading(string? text, out string action, out string rest)
	{
		action = string.Empty;
		rest = (text ?? string.Empty).Trim();
		Match match = LeadingAction.Match(rest);
		if (!match.Success || !HasLetterOrDigit.IsMatch(match.Groups["action"].Value))
		{
			return false;
		}
		action = match.Groups["action"].Value.Trim();
		string text2 = rest;
		int length = match.Length;
		rest = text2.Substring(length, text2.Length - length).Trim();
		return true;
	}

	public static void SplitEdgeStageDirections(string? text, out string leading, out string core, out string trailing)
	{
		leading = string.Empty;
		trailing = string.Empty;
		core = (text ?? string.Empty).Trim();
		Match match = LeadingTagsThenAction.Match(core);
		if (match.Success && HasLetterOrDigit.IsMatch(match.Groups["action"].Value))
		{
			string text2 = match.Groups["tags"].Value.Trim();
			string text3 = "*" + match.Groups["action"].Value.Trim() + "*";
			leading = ((text2.Length == 0) ? text3 : (text2 + " " + text3));
			string text4 = core;
			int length = match.Length;
			core = text4.Substring(length, text4.Length - length).Trim();
		}
		Match match2 = TrailingAction.Match(core);
		if (match2.Success && match2.Index > 0 && HasLetterOrDigit.IsMatch(match2.Groups["action"].Value))
		{
			trailing = "*" + match2.Groups["action"].Value.Trim() + "*";
			core = core.Substring(0, match2.Index).Trim();
		}
	}

	public static string JoinEdgeStageDirections(string leading, string core, string trailing)
	{
		return string.Join(" ", new string[3] { leading, core, trailing }.Where((string part) => !string.IsNullOrWhiteSpace(part))).Trim();
	}

	public static string InferStageDirectionMood(string? action)
	{
		string normalized = (action ?? string.Empty).Trim().ToLowerInvariant();
		if (normalized.Length == 0)
		{
			return string.Empty;
		}
		(string, string[])[] stageDirectionMoods = StageDirectionMoods;
		for (int i = 0; i < stageDirectionMoods.Length; i++)
		{
			var (result, source) = stageDirectionMoods[i];
			if (source.Any((string stem) => normalized.Contains(stem, StringComparison.Ordinal)))
			{
				return result;
			}
		}
		return string.Empty;
	}
}
