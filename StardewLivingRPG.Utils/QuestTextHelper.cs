using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;
using StardewLivingRPG.Systems;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.Utils;

public static class QuestTextHelper
{
	private static readonly string[] SupportedQuestLocales = new string[10] { "es", "pt-br", "ja", "ko", "de", "ru", "fr", "zh-cn", "it", "tr" };

	private static readonly Regex NonAlphaNumericPattern = new Regex("[^a-z0-9]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex CamelCaseSplitPattern = new Regex("(?<!^)([A-Z])", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex TemplateTokenPattern = new Regex("\\{\\{[^}]+\\}\\}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex AsciiWordPattern = new Regex("\\b[A-Za-z]{3,}\\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly HashSet<string> EnglishLeakSensitiveLocales = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ja", "ko", "ru", "zh-cn" };

	private static readonly QuestTextLocaleOverlay EnglishOverlay = new QuestTextLocaleOverlay
	{
		TitleVariants = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase)
		{
			["gather_crop"] = new List<string> { "Gather {{target}}", "Harvest Help: {{target}}", "Field Run: {{target}}" },
			["deliver_item"] = new List<string> { "Supply Drop: {{target}}", "Market Delivery: {{target}}", "Town Delivery: {{target}}" },
			["mine_resource"] = new List<string> { "Mine Run: {{target}}", "Prospector's Call: {{target}}", "Ore Request: {{target}}" },
			["social_visit"] = new List<string> { "Friendly Visit: {{target}}", "Check-In with {{target}}", "Neighborly Errand: {{target}}" },
			["default"] = new List<string> { "Town Request: {{target}}", "Community Task: {{target}}", "Mayor's Request: {{target}}" }
		},
		SummaryTemplates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["gather_crop"] = "{{issuer}} says the town could use {{count}} {{target}}. Bringing them by would keep local shelves steady.",
			["deliver_item"] = "{{issuer}} says the town could use {{count}} {{target}}. Bringing them by would keep local trade moving.",
			["mine_resource"] = "{{issuer}} needs {{count}} {{target}} from the mines to keep rough work supplied.",
			["social_visit"] = "{{issuer}} asked someone to check in with {{target}} and make sure they're doing all right.",
			["default"] = "{{issuer}} posted a town request for {{count}} {{target}}."
		},
		Messages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			["accepted"] = "Accepted request: {{title}}",
			["active_not_found"] = "Active quest not found: {{questId}}",
			["visit_first"] = "Visit {{target}} first, then complete this request.",
			["not_ready"] = "Request not ready yet: {{title}}.",
			["need_items"] = "Need {{need}} {{item}}, but only have {{have}}.",
			["completed"] = "Completed request: {{title}} (+{{reward}}g{{consumed}})",
			["completed_consumed_part"] = ", consumed {{count}} {{item}}",
			["progress_ready"] = "Ready to complete: {{title}}",
			["progress_items"] = "Not ready yet: {{have}}/{{need}} {{item}} delivered.",
			["progress_visit"] = "Not ready yet: visit {{target}} first.",
			["progress_items_bar"] = "Progress: {{have}}/{{need}} {{item}}",
			["progress_visit_bar"] = "Check-in: {{have}}/{{need}} {{target}}"
		}
	};

	private static readonly Dictionary<string, string> NpcAliasMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["qi"] = "MisterQi",
		["mr_qi"] = "MisterQi",
		["wizard"] = "Wizard"
	};

	private static readonly object SyncRoot = new object();

	private static IModHelper? _helper;

	private static IMonitor? _monitor;

	private static readonly Dictionary<string, QuestTextLocaleOverlay?> LocaleOverlayCache = new Dictionary<string, QuestTextLocaleOverlay>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> LocalizedObjectNameCache = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> LocalizedNpcNameCache = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	public static void Initialize(IModHelper helper, IMonitor monitor)
	{
		_helper = helper;
		_monitor = monitor;
		lock (SyncRoot)
		{
			LocaleOverlayCache.Clear();
			LocalizedObjectNameCache.Clear();
			LocalizedNpcNameCache.Clear();
		}
		string[] supportedQuestLocales = SupportedQuestLocales;
		foreach (string locale in supportedQuestLocales)
		{
			GetLocaleOverlay(locale);
		}
	}

	public static string BuildQuestTitle(QuestEntry q)
	{
		QuestTextLocaleOverlay questTextLocaleOverlay = ResolveActiveOverlay();
		string questTargetDisplayName = GetQuestTargetDisplayName(q);
		string key = NormalizeTemplateId(q.TemplateId);
		List<string> list = ((questTextLocaleOverlay.TitleVariants.TryGetValue(key, out List<string> value) && value.Count > 0) ? value : EnglishOverlay.TitleVariants["default"]);
		int index = Math.Abs((q.QuestId ?? string.Empty).GetHashCode()) % list.Count;
		return FormatTemplate(list[index], new Dictionary<string, string> { ["target"] = questTargetDisplayName });
	}

	public static string BuildQuestSummary(QuestEntry q)
	{
		return BuildQuestSummary(q.Issuer, q.TemplateId, q.TargetItem, q.TargetCount);
	}

	public static string BuildQuestSummary(string issuer, string templateId, string target, int count)
	{
		QuestTextLocaleOverlay questTextLocaleOverlay = ResolveActiveOverlay();
		string template = (questTextLocaleOverlay.SummaryTemplates.TryGetValue(NormalizeTemplateId(templateId), out string value) ? value : EnglishOverlay.SummaryTemplates["default"]);
		return FormatTemplate(template, new Dictionary<string, string>
		{
			["issuer"] = GetQuestIssuerDisplayName(issuer),
			["target"] = GetQuestTargetDisplayName(target, string.Equals(templateId, "social_visit", StringComparison.OrdinalIgnoreCase)),
			["count"] = Math.Max(1, count).ToString()
		});
	}

	public static string BuildAcceptedMessage(string title)
	{
		return BuildMessage("accepted", new Dictionary<string, string> { ["title"] = title });
	}

	public static string BuildQuestNotFoundMessage(string questId)
	{
		return BuildMessage("active_not_found", new Dictionary<string, string> { ["questId"] = questId });
	}

	public static string BuildVisitFirstMessage(string target)
	{
		return BuildMessage("visit_first", new Dictionary<string, string> { ["target"] = target });
	}

	public static string BuildNotReadyMessage(string title)
	{
		return BuildMessage("not_ready", new Dictionary<string, string> { ["title"] = title });
	}

	public static string BuildNeedItemsMessage(int need, string item, int have)
	{
		return BuildMessage("need_items", new Dictionary<string, string>
		{
			["need"] = Math.Max(0, need).ToString(),
			["item"] = item,
			["have"] = Math.Max(0, have).ToString()
		});
	}

	public static string BuildCompletedMessage(string title, int rewardGold, int consumedCount, string item)
	{
		string value = ((consumedCount > 0) ? BuildMessage("completed_consumed_part", new Dictionary<string, string>
		{
			["count"] = consumedCount.ToString(),
			["item"] = item
		}) : string.Empty);
		return BuildMessage("completed", new Dictionary<string, string>
		{
			["title"] = title,
			["reward"] = Math.Max(0, rewardGold).ToString(),
			["consumed"] = value
		});
	}

	public static string BuildProgressReadyMessage(string title)
	{
		return BuildMessage("progress_ready", new Dictionary<string, string> { ["title"] = title });
	}

	public static string BuildProgressItemsMessage(int have, int need, string item)
	{
		return BuildMessage("progress_items", new Dictionary<string, string>
		{
			["have"] = Math.Max(0, have).ToString(),
			["need"] = Math.Max(0, need).ToString(),
			["item"] = item
		});
	}

	public static string BuildProgressVisitMessage(string target)
	{
		return BuildMessage("progress_visit", new Dictionary<string, string> { ["target"] = target });
	}

	public static string BuildProgressBarText(QuestEntry quest, QuestProgressResult progress)
	{
		string key = (string.Equals(quest.TemplateId, "social_visit", StringComparison.OrdinalIgnoreCase) ? "progress_visit_bar" : "progress_items_bar");
		return BuildMessage(key, new Dictionary<string, string>
		{
			["have"] = Math.Max(0, progress.HaveCount).ToString(),
			["need"] = Math.Max(0, progress.NeedCount).ToString(),
			["target"] = GetQuestTargetDisplayName(quest),
			["item"] = GetQuestTargetDisplayName(quest)
		});
	}

	public static string GetQuestIssuerDisplayName(string? issuer)
	{
		return ResolveNpcDisplayName(issuer);
	}

	public static string GetQuestTargetDisplayName(QuestEntry quest)
	{
		return GetQuestTargetDisplayName(quest.TargetItem, string.Equals(quest.TemplateId, "social_visit", StringComparison.OrdinalIgnoreCase));
	}

	public static string GetQuestTargetDisplayName(string? target, bool npcTarget = false)
	{
		if (npcTarget)
		{
			return ResolveNpcDisplayName(target);
		}
		return ResolveObjectDisplayName(target);
	}

	public static string GetLocalizedObjectDisplayName(string? objectKey)
	{
		return ResolveObjectDisplayName(objectKey);
	}

	public static string PrettyTarget(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return "Supplies";
		}
		return PrettyName(value);
	}

	public static string PrettyName(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		string text = value.Replace("_", " ").Trim();
		IEnumerable<string> values = from w in text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
			select char.ToUpperInvariant(w[0]) + w.Substring(1, w.Length - 1).ToLowerInvariant();
		return string.Join(' ', values);
	}

	private static string BuildMessage(string key, IReadOnlyDictionary<string, string> tokens)
	{
		QuestTextLocaleOverlay questTextLocaleOverlay = ResolveActiveOverlay();
		string template = (questTextLocaleOverlay.Messages.TryGetValue(key, out string value) ? value : EnglishOverlay.Messages[key]);
		return FormatTemplate(template, tokens);
	}

	private static string ResolveObjectDisplayName(string? target)
	{
		string text = PrettyName(target);
		if (string.IsNullOrWhiteSpace(target))
		{
			return text;
		}
		IReadOnlyDictionary<string, string> localizedObjectNames = GetLocalizedObjectNames();
		string key = NormalizeLookupKey(target);
		string value;
		return (localizedObjectNames.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value)) ? value : text;
	}

	private static string ResolveNpcDisplayName(string? npcName)
	{
		string result = PrettyName(npcName);
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return result;
		}
		IReadOnlyDictionary<string, string> localizedNpcNames = GetLocalizedNpcNames();
		string normalizedNpcName = NormalizeLookupKey(npcName);
		if (TryResolveLocalizedNpcName(localizedNpcNames, normalizedNpcName, out string localized))
		{
			return localized;
		}
		NPC val = TryResolveLiveNpc(npcName);
		if (val != null)
		{
			string text = (((Character)val).displayName ?? string.Empty).Trim();
			if (IsUsableLocalizedNpcName(text))
			{
				return text;
			}
			string text2 = (((Character)val).Name ?? string.Empty).Trim();
			if (IsUsableLocalizedNpcName(text2))
			{
				return text2;
			}
		}
		return result;
	}

	private static IReadOnlyDictionary<string, string> GetLocalizedObjectNames()
	{
		string key = NormalizeLocale(I18n.GetCurrentLocaleCode());
		lock (SyncRoot)
		{
			if (LocalizedObjectNameCache.TryGetValue(key, out IReadOnlyDictionary<string, string> value))
			{
				return value;
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			object obj = TryGetGame1ObjectData();
			if (obj is IDictionary dictionary2)
			{
				foreach (DictionaryEntry item in dictionary2)
				{
					if (item.Value != null)
					{
						string itemId = Convert.ToString(item.Key)?.Trim();
						string raw = TryReadStringMember(item.Value, "Name");
						string value2 = ResolveObjectDataDisplayName(itemId, item.Value);
						string text = NormalizeLookupKey(raw);
						if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(value2) && !dictionary.ContainsKey(text))
						{
							dictionary[text] = value2;
						}
					}
				}
			}
			LocalizedObjectNameCache[key] = dictionary;
			return dictionary;
		}
	}

	private static IReadOnlyDictionary<string, string> GetLocalizedNpcNames()
	{
		string key = NormalizeLocale(I18n.GetCurrentLocaleCode());
		lock (SyncRoot)
		{
			if (LocalizedNpcNameCache.TryGetValue(key, out IReadOnlyDictionary<string, string> value))
			{
				return value;
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			try
			{
				Dictionary<string, string> dictionary2 = Game1.content.Load<Dictionary<string, string>>("Strings\\NPCNames");
				foreach (var (raw, text3) in dictionary2)
				{
					string text4 = NormalizeLookupKey(raw, splitCamelCase: true);
					string text5 = text3?.Trim() ?? string.Empty;
					if (!string.IsNullOrWhiteSpace(text4) && IsUsableLocalizedNpcName(text5) && !dictionary.ContainsKey(text4))
					{
						dictionary[text4] = text5;
					}
				}
			}
			catch (Exception ex)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("Failed to load localized NPC names for quests: " + ex.Message, (LogLevel)0);
				}
			}
			LocalizedNpcNameCache[key] = dictionary;
			return dictionary;
		}
	}

	private static bool TryResolveLocalizedNpcName(IReadOnlyDictionary<string, string> map, string normalizedNpcName, out string localized)
	{
		localized = string.Empty;
		if (string.IsNullOrWhiteSpace(normalizedNpcName))
		{
			return false;
		}
		if (map.TryGetValue(normalizedNpcName, out string value) && IsUsableLocalizedNpcName(value))
		{
			localized = value;
			return true;
		}
		if (!NpcAliasMap.TryGetValue(normalizedNpcName, out string value2))
		{
			return false;
		}
		string key = NormalizeLookupKey(value2, splitCamelCase: true);
		if (map.TryGetValue(key, out string value3) && IsUsableLocalizedNpcName(value3))
		{
			localized = value3;
			return true;
		}
		return false;
	}

	private static NPC? TryResolveLiveNpc(string? npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return null;
		}
		foreach (string item in EnumerateNpcLookupCandidates(npcName))
		{
			try
			{
				NPC characterFromName = Game1.getCharacterFromName(item, false, false);
				if (characterFromName != null)
				{
					return characterFromName;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static IEnumerable<string> EnumerateNpcLookupCandidates(string npcName)
	{
		string trimmed = npcName.Trim();
		if (!string.IsNullOrWhiteSpace(trimmed))
		{
			yield return trimmed;
		}
		string normalized = NormalizeLookupKey(trimmed);
		if (NpcAliasMap.TryGetValue(normalized, out string alias) && !string.Equals(alias, trimmed, StringComparison.OrdinalIgnoreCase))
		{
			yield return alias;
		}
	}

	private static object? TryGetGame1ObjectData()
	{
		BindingFlags bindingAttr = BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		PropertyInfo property = typeof(Game1).GetProperty("objectData", bindingAttr);
		if ((object)property != null)
		{
			return property.GetValue(null);
		}
		return typeof(Game1).GetField("objectData", bindingAttr)?.GetValue(null);
	}

	private static string? ResolveObjectDataDisplayName(string? itemId, object source)
	{
		string text = TryReadStringMember(source, "DisplayName", "Name");
		string text2 = ResolveLocalizedObjectToken(text);
		if (IsUsableLocalizedObjectName(text2))
		{
			return text2;
		}
		if (!string.IsNullOrWhiteSpace(itemId))
		{
			try
			{
				Item val = ItemRegistry.Create("(O)" + itemId, 1, 0, false);
				string text3 = ((val == null) ? null : val.DisplayName?.Trim());
				if (IsUsableLocalizedObjectName(text3))
				{
					return text3;
				}
			}
			catch
			{
			}
		}
		return IsUsableLocalizedObjectName(text) ? text.Trim() : null;
	}

	private static string? ResolveLocalizedObjectToken(string? displayName)
	{
		if (!IsLocalizedTextStringToken(displayName))
		{
			return null;
		}
		string text = displayName;
		string text2 = text.Substring(1, text.Length - 1 - 1);
		string[] array = text2.Split(':', 2, StringSplitOptions.TrimEntries);
		if (array.Length != 2)
		{
			return null;
		}
		try
		{
			string text3 = "LocalizedTextStrings\\";
			if (!array[0].StartsWith(text3, StringComparison.Ordinal))
			{
				return null;
			}
			LocalizedContentManager content = Game1.content;
			text = array[0];
			int length = text3.Length;
			string text4 = content.LoadString("Strings\\" + text.Substring(length, text.Length - length) + ":" + array[1]);
			return string.IsNullOrWhiteSpace(text4) ? null : text4.Trim();
		}
		catch
		{
			return null;
		}
	}

	private static bool IsLocalizedTextStringToken(string? text)
	{
		return !string.IsNullOrWhiteSpace(text) && text.StartsWith("[LocalizedTextStrings\\", StringComparison.Ordinal) && text.EndsWith("]", StringComparison.Ordinal);
	}

	private static bool IsUsableLocalizedObjectName(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string text2 = text.Trim();
		return !IsLocalizedTextStringToken(text2) && !LooksLikeLocalizedObjectMojibake(text2);
	}

	private static bool IsUsableLocalizedNpcName(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string text2 = text.Trim();
		if (IsLocalizedTextStringToken(text2) || LooksLikeLocalizedObjectMojibake(text2))
		{
			return false;
		}
		return !text2.All((char c) => c == '*');
	}

	private static bool LooksLikeLocalizedObjectMojibake(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return text.Contains('\ufffd') || text.Contains("Ãƒ", StringComparison.Ordinal) || text.Contains("Ã‚", StringComparison.Ordinal) || text.Contains("ï¿½", StringComparison.Ordinal) || LooksLikeBrokenUtf8Pair(text, 'Ã') || LooksLikeBrokenUtf8Pair(text, 'Â') || LooksLikeBrokenUtf8Pair(text, 'Ð') || LooksLikeBrokenUtf8Pair(text, 'Ñ');
	}

	private static bool LooksLikeBrokenUtf8Pair(string text, char marker)
	{
		for (int i = 0; i < text.Length - 1; i++)
		{
			if (text[i] == marker)
			{
				char c = text[i + 1];
				if ((c >= '\u0080' && c <= '¿') || char.IsLetter(c))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static string? TryReadStringMember(object source, params string[] memberNames)
	{
		BindingFlags bindingAttr = BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		foreach (string name in memberNames)
		{
			PropertyInfo property = source.GetType().GetProperty(name, bindingAttr);
			if ((object)property != null)
			{
				string text = Convert.ToString(property.GetValue(source));
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text.Trim();
				}
			}
			FieldInfo field = source.GetType().GetField(name, bindingAttr);
			if ((object)field != null)
			{
				string text2 = Convert.ToString(field.GetValue(source));
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2.Trim();
				}
			}
		}
		return null;
	}

	private static QuestTextLocaleOverlay ResolveActiveOverlay()
	{
		foreach (string item in BuildLocaleFallback(I18n.GetCurrentLocaleCode()))
		{
			QuestTextLocaleOverlay localeOverlay = GetLocaleOverlay(item);
			if (localeOverlay != null)
			{
				return localeOverlay;
			}
		}
		return EnglishOverlay;
	}

	private static QuestTextLocaleOverlay? GetLocaleOverlay(string locale)
	{
		string text = NormalizeLocale(locale);
		lock (SyncRoot)
		{
			if (LocaleOverlayCache.TryGetValue(text, out QuestTextLocaleOverlay value))
			{
				return value;
			}
		}
		QuestTextLocaleOverlay questTextLocaleOverlay = null;
		if (_helper != null)
		{
			try
			{
				questTextLocaleOverlay = _helper.Data.ReadJsonFile<QuestTextLocaleOverlay>("assets/quest-text." + text + ".json");
			}
			catch (Exception ex)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log("Failed to load quest locale overlay '" + text + "': " + ex.Message, (LogLevel)3);
				}
			}
		}
		if (questTextLocaleOverlay != null)
		{
			ValidateOverlay(text, questTextLocaleOverlay);
		}
		lock (SyncRoot)
		{
			LocaleOverlayCache[text] = questTextLocaleOverlay;
		}
		return questTextLocaleOverlay;
	}

	private static void ValidateOverlay(string locale, QuestTextLocaleOverlay overlay)
	{
		foreach (string key in EnglishOverlay.TitleVariants.Keys)
		{
			if (!overlay.TitleVariants.TryGetValue(key, out List<string> value) || value.Count == 0)
			{
				IMonitor? monitor = _monitor;
				if (monitor != null)
				{
					monitor.Log($"Quest locale overlay '{locale}' is missing title variants for '{key}'.", (LogLevel)3);
				}
				continue;
			}
			foreach (string item in value)
			{
				WarnIfCorruptedText(locale, "TitleVariants." + key, item);
				WarnIfLikelyEnglish(locale, "TitleVariants." + key, item);
			}
		}
		foreach (string key2 in EnglishOverlay.SummaryTemplates.Keys)
		{
			if (!overlay.SummaryTemplates.ContainsKey(key2))
			{
				IMonitor? monitor2 = _monitor;
				if (monitor2 != null)
				{
					monitor2.Log($"Quest locale overlay '{locale}' is missing summary template for '{key2}'.", (LogLevel)3);
				}
			}
			else
			{
				WarnIfCorruptedText(locale, "SummaryTemplates." + key2, overlay.SummaryTemplates[key2]);
				WarnIfLikelyEnglish(locale, "SummaryTemplates." + key2, overlay.SummaryTemplates[key2]);
			}
		}
		foreach (string key3 in EnglishOverlay.Messages.Keys)
		{
			if (!overlay.Messages.ContainsKey(key3))
			{
				IMonitor? monitor3 = _monitor;
				if (monitor3 != null)
				{
					monitor3.Log($"Quest locale overlay '{locale}' is missing message '{key3}'.", (LogLevel)3);
				}
			}
			else
			{
				WarnIfCorruptedText(locale, "Messages." + key3, overlay.Messages[key3]);
				WarnIfLikelyEnglish(locale, "Messages." + key3, overlay.Messages[key3]);
			}
		}
	}

	private static void WarnIfCorruptedText(string locale, string fieldName, string? text)
	{
		if (!string.IsNullOrWhiteSpace(text) && (text.Contains("??", StringComparison.Ordinal) || text.Contains("Ã", StringComparison.Ordinal) || text.Contains("Â", StringComparison.Ordinal) || ContainsBrokenQuestionMark(text)))
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log($"Quest locale overlay '{locale}' field '{fieldName}' looks corrupted: '{text}'", (LogLevel)3);
			}
		}
	}

	private static bool ContainsBrokenQuestionMark(string text)
	{
		for (int i = 1; i < text.Length - 1; i++)
		{
			if (text[i] == '?' && char.IsLetter(text[i - 1]) && char.IsLetter(text[i + 1]))
			{
				return true;
			}
		}
		return false;
	}

	private static void WarnIfLikelyEnglish(string locale, string fieldName, string? text)
	{
		if (string.IsNullOrWhiteSpace(text) || !EnglishLeakSensitiveLocales.Contains(locale))
		{
			return;
		}
		string input = TemplateTokenPattern.Replace(text, " ").Replace("g", " ", StringComparison.Ordinal);
		if (AsciiWordPattern.IsMatch(input))
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log($"Quest locale overlay '{locale}' field '{fieldName}' still looks English: '{text}'", (LogLevel)3);
			}
		}
	}

	private static IEnumerable<string> BuildLocaleFallback(string? rawLocale)
	{
		string text = NormalizeLocale(rawLocale);
		string[] array = text.Split('-', StringSplitOptions.RemoveEmptyEntries);
		if (array.Length == 0)
		{
			return new string[1] { "en" };
		}
		if (array.Length == 1)
		{
			return new string[2] { text, "en" };
		}
		return new string[3]
		{
			text,
			array[0],
			"en"
		};
	}

	private static string NormalizeTemplateId(string? templateId)
	{
		string text = (templateId ?? string.Empty).Trim().ToLowerInvariant();
		return string.IsNullOrWhiteSpace(text) ? "default" : text;
	}

	private static string NormalizeLocale(string? locale)
	{
		if (string.IsNullOrWhiteSpace(locale))
		{
			return "en";
		}
		return locale.Trim().Replace('_', '-').ToLowerInvariant();
	}

	private static string NormalizeLookupKey(string? raw, bool splitCamelCase = false)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return string.Empty;
		}
		string text = raw.Trim();
		if (splitCamelCase)
		{
			text = CamelCaseSplitPattern.Replace(text, "_$1");
		}
		text = text.Replace(' ', '_').Replace('-', '_').Replace("'", string.Empty, StringComparison.Ordinal);
		text = NonAlphaNumericPattern.Replace(text.ToLowerInvariant(), "_");
		return text.Trim('_');
	}

	private static string FormatTemplate(string template, IReadOnlyDictionary<string, string> tokens)
	{
		string text = template ?? string.Empty;
		foreach (var (text4, text5) in tokens)
		{
			text = text.Replace("{{" + text4 + "}}", text5 ?? string.Empty, StringComparison.Ordinal);
		}
		return text;
	}
}
