using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using StardewLivingRPG.Config;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcSpeechBubbleService
{
	private sealed class PendingBubble
	{
		public string NpcId { get; init; } = string.Empty;

		public Queue<string> Chunks { get; init; } = new Queue<string>();

		public DateTime NextDisplayUtc { get; set; }
	}

	private sealed class EncounterBubble
	{
		public string EncounterId { get; init; } = string.Empty;

		public string SpeakerNpcId { get; init; } = string.Empty;

		public string Text { get; init; } = string.Empty;

		public int SequenceIndex { get; init; }

		public long Order { get; init; }
	}

	private const int EncounterBubbleMinDurationMs = 900;

	private const int EncounterBubbleMaxDurationMs = 3000;

	private const int EncounterBubblePauseBetweenMs = 120;

	private const int EncounterBubbleCharDurationMs = 22;

	private readonly ModConfig _config;

	private readonly Dictionary<string, PendingBubble> _pendingByNpcId = new Dictionary<string, PendingBubble>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, List<EncounterBubble>> _encounterBubbles = new Dictionary<string, List<EncounterBubble>>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, int> _encounterDisplayIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, DateTime> _encounterNextDisplayUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, DateTime> _encounterLastBubbleEndUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _encounterBubblesEverQueued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _encounterBubblesDisplayed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private long _encounterBubbleOrderCounter;

	private static readonly Regex LeadingMetadataRegex = new Regex("^[^\\w]*(?:(?:<\\s*(?:emotion|mood|state)\\s*:\\s*[^>]+>\\s*)|(?:\\[\\s*(?:emotion|mood|state)\\s*:\\s*[^\\]]+\\]\\s*)|(?:\\(\\s*(?:emotion|mood|state)\\s*:\\s*[^)]+\\)\\s*)|(?:\\*?\\s*(?:emotion|mood|state)\\s*[:=]\\s*[a-z_]+\\*?\\s*))+\\s*", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex LeadingSpeakerTagRegex = new Regex("^\\s*<\\s*[^<>:]{1,40}\\s*>\\s*", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex InlineMetadataRegex = new Regex("(?:<\\s*(?:emotion|mood|state)\\s*:\\s*[^>]+>)|(?:\\[\\s*(?:emotion|mood|state)\\s*:\\s*[^\\]]+\\])|(?:\\(\\s*(?:emotion|mood|state)\\s*:\\s*[^)]+\\))", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex BubbleRolePrefixRegex = new Regex("^\\s*/?(?:assistant|npc|bot|system)\\b(?:\\s*[:>\\-./\\\\|]+\\s*|\\s+|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex BubbleNoteWrapperRegex = new Regex("(?:\\(\\s*(?:note|ooc|meta|instruction)\\b[^)]*\\))|(?:\\[\\s*(?:note|ooc|meta|instruction)\\b[^\\]]*\\])", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex BubbleInstructionRegex = new Regex("\\b(?:note|ooc|meta|instruction|reply in|no further response needed|do not|bubble-ready|in-character sentences only|emit commands?|continue naturally from|face-to-face encounter turn|keep command names and argument keys in english|localize only player-facing values|structured command outputs?|json|schema|mutation names?)\\b", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex EncounterPromptScaffoldRegex = new Regex("(?:^LANGUAGE_RULE\\b|^Face-to-face encounter turn\\b|^Current time:\\s*|^Context:\\s*|^Continuation context:\\s*|^Opener style:\\s*|\\bReply in\\s+1-2\\s+short\\b|\\bDo not emit commands\\b|\\bSpeak directly to\\b|\\bContinue naturally from:\\s*|bubble-ready\\b|in-character sentences only\\b|^You are\\s+[^,]+,\\s|^Wrap up the conversation naturally\\b|^Keep it grounded and specific\\b|^The previous line already sounded like a goodbye\\b|^If you already said goodbye\\b|^You already spoke with\\b|^Greet them naturally\\b|\\bDo not repeat the same farewell\\b|\\bKeep command names and argument keys in English\\b|\\blocalize only player-facing values\\b|^QUEST_RULE\\b|^EVENT_QUALITY_RULE\\b|^RUMOR_CMD_RULE\\b|^SOCIAL_RULE\\b|^INTEREST_RULE\\b|^MARKET_MOD_RULE\\b|^LANGUAGE_RULE\\b|^STYLE:\\s*For structured command outputs\\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex EncounterCommandLeakRegex = new Regex("(?:^\\s*(?:adjust[_\\s]+reputation|shift[_\\s]+interest[_\\s]+influence|apply[_\\s]+market[_\\s]+modifier|spread[_\\s]+rumor|publish[_\\s]+rumor|publish[_\\s]+article|propose[_\\s]+quest|record[_\\s]+town[_\\s]+event|record[_\\s]+memory[_\\s]+fact|adjust[_\\s]+town[_\\s]+sentiment|update[_\\s]+romance[_\\s]+profile|propose[_\\s]+micro[_\\s]+date)\\b|\"(?:command|arguments|npc_id|intent_id)\"\\s*:)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex AsciiWordPattern = new Regex("[A-Za-z]{4,}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	public NpcSpeechBubbleService(ModConfig config)
	{
		_config = config;
	}

	public void QueueTranscriptLine(string npcId, string text)
	{
		List<string> list = ChunkText(SanitizeBubbleText(text), _config.BubbleMaxChars);
		if (list.Count == 0)
		{
			return;
		}
		if (!_pendingByNpcId.TryGetValue(npcId, out PendingBubble value))
		{
			value = new PendingBubble
			{
				NpcId = npcId,
				NextDisplayUtc = DateTime.UtcNow
			};
			_pendingByNpcId[npcId] = value;
		}
		foreach (string item in list)
		{
			value.Chunks.Enqueue(item);
		}
	}

	public void QueueEncounterBubble(string encounterId, string speakerNpcId, string text, int sequenceIndex)
	{
		text = SanitizeEncounterBubbleText(text);
		if (string.IsNullOrWhiteSpace(encounterId) || string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		if (!_encounterBubbles.TryGetValue(encounterId, out List<EncounterBubble> value))
		{
			value = new List<EncounterBubble>();
			_encounterBubbles[encounterId] = value;
			_encounterDisplayIndex[encounterId] = 0;
			_encounterNextDisplayUtc[encounterId] = DateTime.UtcNow;
		}
		_encounterBubblesEverQueued.Add(encounterId);
		List<string> list = ChunkText(text, _config.BubbleMaxChars);
		foreach (string item in list)
		{
			value.Add(new EncounterBubble
			{
				EncounterId = encounterId,
				SpeakerNpcId = speakerNpcId,
				Text = item,
				SequenceIndex = sequenceIndex,
				Order = ++_encounterBubbleOrderCounter
			});
		}
		value.Sort((EncounterBubble a, EncounterBubble b) =>
		{
			int num = a.SequenceIndex.CompareTo(b.SequenceIndex);
			return (num != 0) ? num : a.Order.CompareTo(b.Order);
		});
	}

	public void CancelEncounterBubbles(string encounterId)
	{
		ForgetEncounter(encounterId);
	}

	public void ForgetEncounter(string encounterId)
	{
		ClearEncounterActiveState(encounterId);
		_encounterBubblesEverQueued.Remove(encounterId);
		_encounterBubblesDisplayed.Remove(encounterId);
	}

	public bool HasEncounterBubblesRemaining(string encounterId)
	{
		List<EncounterBubble> value;
		int value2;
		return _encounterBubbles.TryGetValue(encounterId, out value) && _encounterDisplayIndex.TryGetValue(encounterId, out value2) && value2 < value.Count;
	}

	public bool IsEncounterReadyForNextBubble(string encounterId)
	{
		if (!_encounterBubbles.TryGetValue(encounterId, out List<EncounterBubble> value))
		{
			return true;
		}
		if (!_encounterDisplayIndex.TryGetValue(encounterId, out var value2))
		{
			return true;
		}
		if (value2 < value.Count)
		{
			return false;
		}
		DateTime value3;
		return !_encounterNextDisplayUtc.TryGetValue(encounterId, out value3) || DateTime.UtcNow >= value3;
	}

	public bool IsLastBubbleFinished(string encounterId)
	{
		DateTime value;
		return !_encounterLastBubbleEndUtc.TryGetValue(encounterId, out value) || DateTime.UtcNow >= value;
	}

	public int Tick(Func<string, NPC?> resolveNpc, Func<string, string, bool>? validateEncounterSpeaker = null)
	{
		int num = 0;
		string[] array = _pendingByNpcId.Keys.ToArray();
		foreach (string key in array)
		{
			PendingBubble pendingBubble = _pendingByNpcId[key];
			if (pendingBubble.Chunks.Count == 0)
			{
				_pendingByNpcId.Remove(key);
			}
			else
			{
				if (DateTime.UtcNow < pendingBubble.NextDisplayUtc)
				{
					continue;
				}
				NPC val = resolveNpc(pendingBubble.NpcId);
				if (val == null)
				{
					_pendingByNpcId.Remove(key);
					continue;
				}
				string text = SanitizeBubbleText(pendingBubble.Chunks.Dequeue());
				if (string.IsNullOrWhiteSpace(text))
				{
					if (pendingBubble.Chunks.Count == 0)
					{
						_pendingByNpcId.Remove(key);
					}
					continue;
				}
				val.showTextAboveHead(text, (Nullable)null, 2, 3000, 0);
				TrySetTextAboveHeadTimer(val, GetBubbleDurationMs(text));
				pendingBubble.NextDisplayUtc = DateTime.UtcNow.AddMilliseconds(GetBubbleDurationMs(text) + _config.BubblePauseBetweenMs);
				num++;
				if (pendingBubble.Chunks.Count == 0)
				{
					_pendingByNpcId.Remove(key);
				}
			}
		}
		string[] array2 = _encounterBubbles.Keys.ToArray();
		foreach (string text2 in array2)
		{
			if (!_encounterDisplayIndex.TryGetValue(text2, out var value))
			{
				continue;
			}
			if (!_encounterBubbles.TryGetValue(text2, out List<EncounterBubble> value2))
			{
				ClearEncounterActiveState(text2);
			}
			else if (value >= value2.Count)
			{
				if (IsLastBubbleFinished(text2))
				{
					ClearEncounterActiveState(text2);
				}
			}
			else
			{
				if (_encounterNextDisplayUtc.TryGetValue(text2, out var value3) && DateTime.UtcNow < value3)
				{
					continue;
				}
				EncounterBubble encounterBubble = value2[value];
				if (validateEncounterSpeaker != null && !validateEncounterSpeaker(text2, encounterBubble.SpeakerNpcId))
				{
					ClearEncounterActiveState(text2);
					continue;
				}
				NPC val2 = resolveNpc(encounterBubble.SpeakerNpcId);
				if (val2 == null)
				{
					ClearEncounterActiveState(text2);
					continue;
				}
				string text3 = SanitizeEncounterBubbleText(encounterBubble.Text);
				if (string.IsNullOrWhiteSpace(text3))
				{
					_encounterDisplayIndex[text2] = value + 1;
					continue;
				}
				int encounterBubbleDurationMs = GetEncounterBubbleDurationMs(text3);
				val2.showTextAboveHead(text3, (Nullable)null, 2, 3000, 0);
				TrySetTextAboveHeadTimer(val2, encounterBubbleDurationMs);
				_encounterBubblesDisplayed.Add(text2);
				_encounterDisplayIndex[text2] = value + 1;
				_encounterNextDisplayUtc[text2] = DateTime.UtcNow.AddMilliseconds(encounterBubbleDurationMs + 120);
				if (value + 1 >= value2.Count)
				{
					_encounterLastBubbleEndUtc[text2] = DateTime.UtcNow.AddMilliseconds(encounterBubbleDurationMs);
				}
				num++;
			}
		}
		return num;
	}

	public void CancelAll()
	{
		_pendingByNpcId.Clear();
		_encounterBubbles.Clear();
		_encounterDisplayIndex.Clear();
		_encounterNextDisplayUtc.Clear();
		_encounterLastBubbleEndUtc.Clear();
		_encounterBubblesEverQueued.Clear();
		_encounterBubblesDisplayed.Clear();
	}

	private void ClearEncounterActiveState(string encounterId)
	{
		_encounterBubbles.Remove(encounterId);
		_encounterDisplayIndex.Remove(encounterId);
		_encounterNextDisplayUtc.Remove(encounterId);
		_encounterLastBubbleEndUtc.Remove(encounterId);
	}

	public bool WereEncounterBubblesEverQueued(string encounterId)
	{
		return _encounterBubblesEverQueued.Contains(encounterId);
	}

	public bool WereEncounterBubblesDisplayed(string encounterId)
	{
		return _encounterBubblesDisplayed.Contains(encounterId);
	}

	public static List<string> ChunkText(string? text, int maxChars)
	{
		string text2 = Normalize(text);
		List<string> list = new List<string>();
		if (string.IsNullOrWhiteSpace(text2) || maxChars <= 4)
		{
			return list;
		}
		string text3 = string.Empty;
		foreach (string item in SplitSentenceUnits(text2))
		{
			if (string.IsNullOrWhiteSpace(item))
			{
				continue;
			}
			if (item.Length <= maxChars)
			{
				if (string.IsNullOrWhiteSpace(text3))
				{
					text3 = item;
					continue;
				}
				string text4 = text3 + " " + item;
				if (text4.Length <= maxChars)
				{
					text3 = text4;
					continue;
				}
				list.Add(text3);
				text3 = item;
			}
			else
			{
				if (!string.IsNullOrWhiteSpace(text3))
				{
					list.Add(text3);
					text3 = string.Empty;
				}
				list.AddRange(SplitLongUnit(item));
			}
		}
		if (!string.IsNullOrWhiteSpace(text3))
		{
			list.Add(text3);
		}
		return list;
	}

	public int GetBubbleDurationMs(string? text)
	{
		string text2 = Normalize(text);
		float num = Math.Clamp(_config.BubbleDurationMultiplier, 0.5f, 3f);
		int min = (int)Math.Round((float)_config.BubbleMinDurationMs * num);
		int max = (int)Math.Round((float)_config.BubbleMaxDurationMs * num);
		int value = (int)Math.Round((float)(_config.BubbleMinDurationMs + text2.Length * 35) * num);
		return Math.Clamp(value, min, max);
	}

	public int GetEncounterBubbleDurationMs(string? text)
	{
		string text2 = Normalize(text);
		float num = Math.Clamp(_config.BubbleDurationMultiplier, 0.5f, 3f);
		int min = (int)Math.Round(900f * num);
		int max = (int)Math.Round(3000f * num);
		int value = (int)Math.Round((float)(900 + text2.Length * 22) * num);
		return Math.Clamp(value, min, max);
	}

	private static string Normalize(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		return string.Join(" ", text.Trim().Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal)
			.Split(' ', StringSplitOptions.RemoveEmptyEntries));
	}

	private static List<string> SplitSentenceUnits(string text)
	{
		List<string> list = new List<string>();
		int num = 0;
		for (int i = 0; i < text.Length; i++)
		{
			if (IsTerminalPunctuation(text[i]) && (i + 1 >= text.Length || !IsTerminalPunctuation(text[i + 1])))
			{
				int j;
				for (j = i + 1; j < text.Length && char.IsWhiteSpace(text[j]); j++)
				{
				}
				int num2 = num;
				string text2 = text.Substring(num2, j - num2).Trim();
				if (!string.IsNullOrWhiteSpace(text2))
				{
					list.Add(text2);
				}
				num = j;
			}
		}
		if (num < text.Length)
		{
			int num2 = num;
			string text3 = text.Substring(num2, text.Length - num2).Trim();
			if (!string.IsNullOrWhiteSpace(text3))
			{
				list.Add(text3);
			}
		}
		return (list.Count > 0) ? list : new List<string> { text };
	}

	private static List<string> SplitLongUnit(string text)
	{
		List<string> list = new List<string>();
		string text2 = Normalize(text).Trim();
		if (string.IsNullOrWhiteSpace(text2))
		{
			return list;
		}
		string[] array = text2.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length <= 1)
		{
			return SplitLongToken(text2);
		}
		int num = FindBestBalancedSplitIndex(array);
		if (num <= 0 || num >= array.Length)
		{
			return SplitLongToken(text2);
		}
		string text3 = string.Join(" ", array[..num]).Trim();
		string text4 = string.Join(" ", array[num..]).Trim();
		if (string.IsNullOrWhiteSpace(text3) || string.IsNullOrWhiteSpace(text4))
		{
			return SplitLongToken(text2);
		}
		list.Add(text3 + "...");
		list.Add(text4);
		return list;
	}

	private static int FindBestBalancedSplitIndex(string[] words)
	{
		int result = -1;
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		for (int i = 1; i < words.Length; i++)
		{
			string text = string.Join(" ", words[..i]).Trim();
			string text2 = string.Join(" ", words[i..]).Trim();
			if (text.Length != 0 && text2.Length != 0)
			{
				int num3 = text.Length + 3;
				int num4 = Math.Abs(num3 - text2.Length);
				int num5 = Math.Max(num3, text2.Length);
				if (num4 < num || (num4 == num && num5 < num2))
				{
					num = num4;
					num2 = num5;
					result = i;
				}
			}
		}
		return result;
	}

	private static List<string> SplitLongToken(string text)
	{
		int num = text.Length / 2;
		if (num <= 0 || num >= text.Length)
		{
			return new List<string> { text };
		}
		string text2 = text.Substring(0, num).TrimEnd();
		int num2 = num;
		string text3 = text.Substring(num2, text.Length - num2).TrimStart();
		if (text2.Length == 0 || text3.Length == 0)
		{
			return new List<string> { text };
		}
		return new List<string>
		{
			text2 + "...",
			text3
		};
	}

	private static bool IsTerminalPunctuation(char value)
	{
		if (value == '!' || value == '.' || value == '?')
		{
			return true;
		}
		return false;
	}

	internal static string StripEmotionMetadata(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		return LeadingMetadataRegex.Replace(text, string.Empty).TrimStart();
	}

	internal static string SanitizeBubbleText(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string input = StripEmotionMetadata(LeadingSpeakerTagRegex.Replace(text, string.Empty));
		input = InlineMetadataRegex.Replace(input, string.Empty);
		input = BubbleNoteWrapperRegex.Replace(input, string.Empty);
		input = NormalizeBubbleGlyphs(input);
		List<string> list = new List<string>();
		foreach (string item in SplitSentenceUnits(Normalize(input)))
		{
			string text2 = BubbleRolePrefixRegex.Replace(item.Trim(), string.Empty).Trim();
			if (!string.IsNullOrWhiteSpace(text2) && !BubbleInstructionRegex.IsMatch(text2))
			{
				list.Add(text2);
			}
		}
		return Normalize(string.Join(" ", list));
	}

	private static string NormalizeBubbleGlyphs(string text)
	{
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		foreach (char c in text)
		{
			switch (c)
			{
			case '‘':
			case '‚':
				stringBuilder.Append('\'');
				break;
			case '“':
			case '”':
			case '„':
				stringBuilder.Append('"');
				break;
			case '…':
				stringBuilder.Append("...");
				break;
			default:
				stringBuilder.Append(c);
				break;
			case '$':
			case '*':
			case '<':
			case '=':
			case '>':
			case '@':
			case '^':
			case '`':
				break;
			}
		}
		return stringBuilder.ToString();
	}

	internal static string SanitizeEncounterBubbleText(string? text)
	{
		if (LooksLikeEncounterCommandLeak(text))
		{
			return string.Empty;
		}
		string text2 = SanitizeBubbleText(text);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return string.Empty;
		}
		string locale = NormalizeLocale(I18n.GetCurrentLocaleCode());
		List<string> list = new List<string>();
		foreach (string item in SplitSentenceUnits(text2))
		{
			string text3 = Normalize(item).Trim();
			if (!string.IsNullOrWhiteSpace(text3) && !EncounterPromptScaffoldRegex.IsMatch(text3) && (!IsEnglishLeakSensitiveLocale(locale) || !LooksLikeEnglishPromptLeak(text3)))
			{
				list.Add(text3);
			}
		}
		return Normalize(string.Join(" ", list));
	}

	internal static bool LooksLikeEncounterCommandLeak(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return EncounterCommandLeakRegex.IsMatch(text);
	}

	internal static bool LooksLikeEncounterPromptLeak(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return EncounterPromptScaffoldRegex.IsMatch(text) || text.Contains("Keep command names and argument keys in English", StringComparison.OrdinalIgnoreCase) || text.Contains("localize only player-facing values", StringComparison.OrdinalIgnoreCase) || text.Contains("structured command outputs", StringComparison.OrdinalIgnoreCase) || text.Contains("Face-to-face encounter turn", StringComparison.OrdinalIgnoreCase) || text.Contains("bubble-ready", StringComparison.OrdinalIgnoreCase);
	}

	private static bool LooksLikeEnglishPromptLeak(string text)
	{
		return AsciiWordPattern.IsMatch(text) && EncounterPromptScaffoldRegex.IsMatch(text);
	}

	private static bool IsEnglishLeakSensitiveLocale(string locale)
	{
		int result;
		switch (locale)
		{
		default:
			result = (locale.StartsWith("zh", StringComparison.Ordinal) ? 1 : 0);
			break;
		case "ja":
		case "ko":
		case "ru":
			result = 1;
			break;
		}
		return (byte)result != 0;
	}

	private static string NormalizeLocale(string? locale)
	{
		if (string.IsNullOrWhiteSpace(locale))
		{
			return "en";
		}
		return locale.Trim().Replace('_', '-').ToLowerInvariant();
	}

	private static void TrySetTextAboveHeadTimer(NPC npc, int durationMs)
	{
		FieldInfo field = ((object)npc).GetType().GetField("textAboveHeadTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)field != null && field.FieldType == typeof(int))
		{
			field.SetValue(npc, durationMs);
			return;
		}
		PropertyInfo property = ((object)npc).GetType().GetProperty("textAboveHeadTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if ((object)property != null && property.CanWrite && property.PropertyType == typeof(int))
		{
			property.SetValue(npc, durationMs);
		}
	}
}
