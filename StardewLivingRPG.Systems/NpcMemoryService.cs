using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;

namespace StardewLivingRPG.Systems;

public sealed class NpcMemoryService
{
	private const int MaxFacts = 200;

	private const int MaxTurns = 40;

	private const int MaxImportantMemories = 64;

	private static readonly HashSet<string> ImportantCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "promise", "secret", "preference", "relationship" };

	private static readonly string[] SecretPhrases = new string[7] { "secret", "between us", "don't tell", "dont tell", "keep this private", "keep it private", "confidential" };

	private static readonly string[] PromisePhrases = new string[9] { "promise", "i will", "i'll", "ill", "count on me", "deal", "agreed", "swear", "i can do that" };

	private static readonly string[] PreferencePhrases = new string[8] { "favorite", "favourite", "prefer", "like", "love", "hate", "dislike", "allergic" };

	public void WriteFact(SaveState state, string npcName, string category, string text, int day, int weight = 2, string visibility = "npc_only", string status = "active", string sourceRefKind = "chat_rule", string sourceRefId = "", string sourceExchangeId = "")
	{
		if (string.IsNullOrWhiteSpace(npcName) || string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		NpcMemoryProfile profile = GetProfile(state, npcName);
		string canonical = text.Trim();
		if (!profile.Facts.Any((NpcMemoryFact f) => string.Equals(f.Text, canonical, StringComparison.OrdinalIgnoreCase)))
		{
			string text2 = NormalizeCategory(category);
			profile.Facts.Add(new NpcMemoryFact
			{
				FactId = $"{npcName}:{text2}:{day}:{Math.Abs(canonical.GetHashCode()) % 100000}",
				Category = text2,
				Text = canonical,
				Day = day,
				Weight = Math.Clamp(weight, 1, 5),
				LastReferencedDay = day
			});
			if (ImportantCategories.Contains(text2))
			{
				string text3 = BuildImportantMemorySummary(npcName, text2, canonical);
				UpsertImportantMemory(state, npcName, string.IsNullOrWhiteSpace(sourceRefId) ? $"{text2}:{Math.Abs(text3.GetHashCode()) % 100000}" : (text2 + ":" + sourceRefId), text2, text3, Math.Max(2, Math.Clamp(weight, 1, 5)), day, NormalizeVisibility(visibility, text2), NormalizeStatus(status), string.IsNullOrWhiteSpace(sourceRefKind) ? "chat_rule" : sourceRefKind, sourceRefId, sourceExchangeId, canonical, ExtractTags(canonical).ToArray());
			}
			profile.LastUpdatedDay = day;
			Prune(profile);
		}
	}

	public void WriteTurn(SaveState state, string npcName, string playerText, string npcText, int day)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return;
		}
		string text = playerText?.Trim() ?? string.Empty;
		string text2 = npcText?.Trim() ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text) && string.IsNullOrWhiteSpace(text2))
		{
			return;
		}
		NpcMemoryProfile profile = GetProfile(state, npcName);
		string[] array = ExtractTags(text).ToArray();
		NpcMemoryTurn npcMemoryTurn = null;
		if (!string.IsNullOrWhiteSpace(text2) && string.IsNullOrWhiteSpace(text))
		{
			npcMemoryTurn = profile.RecentTurns.LastOrDefault((NpcMemoryTurn turn) => turn.Day == day && string.IsNullOrWhiteSpace(turn.NpcText) && !string.IsNullOrWhiteSpace(turn.PlayerText));
		}
		if (npcMemoryTurn != null)
		{
			npcMemoryTurn.NpcText = text2;
			if (array.Length != 0)
			{
				npcMemoryTurn.Tags = npcMemoryTurn.Tags.Concat(array).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
			}
		}
		else
		{
			profile.RecentTurns.Add(new NpcMemoryTurn
			{
				Day = day,
				PlayerText = text,
				NpcText = text2,
				Tags = array
			});
		}
		string[] array2 = array;
		foreach (string key in array2)
		{
			profile.TopicCounters.TryGetValue(key, out var value);
			profile.TopicCounters[key] = value + 1;
		}
		profile.LastUpdatedDay = day;
		Prune(profile);
	}

	public void PromoteImportantConversation(SaveState state, string npcName, TranscriptExchange exchange, int day)
	{
		if (exchange == null || string.IsNullOrWhiteSpace(npcName))
		{
			return;
		}
		string text = exchange.PlayerText ?? string.Empty;
		string text2 = exchange.NpcText ?? string.Empty;
		string text3 = (text + " " + text2).Trim();
		if (string.IsNullOrWhiteSpace(text3))
		{
			return;
		}
		string text4 = DetectConversationCategory(text3);
		if (ImportantCategories.Contains(text4))
		{
			string visibility = (text4.Equals("secret", StringComparison.OrdinalIgnoreCase) ? "private" : "npc_only");
			string status = (text4.Equals("promise", StringComparison.OrdinalIgnoreCase) ? "active" : "resolved");
			string text5 = BuildConversationSummary(npcName, text4, text, text2);
			if (!string.IsNullOrWhiteSpace(text5))
			{
				UpsertImportantMemory(state, npcName, text4 + ":" + exchange.RequestToken, text4, text5, Math.Max(3, exchange.Importance), day, visibility, status, "chat", exchange.RequestToken, exchange.ExchangeId, TrimForPrompt(text3, 120), ExtractTags(text3).ToArray());
			}
		}
	}

	public void SyncQuestLifecycleMemories(SaveState state)
	{
		foreach (QuestEntry item in state.Quests.Active.Where((QuestEntry q) => !string.IsNullOrWhiteSpace(q.Issuer)))
		{
			UpsertQuestPromise(state, item, "active", state.Calendar.Day);
		}
		foreach (QuestEntry item2 in state.Quests.Completed.Where((QuestEntry q) => !string.IsNullOrWhiteSpace(q.Issuer)))
		{
			UpsertQuestPromise(state, item2, "kept", state.Calendar.Day);
		}
		foreach (QuestEntry item3 in state.Quests.Failed.Where((QuestEntry q) => !string.IsNullOrWhiteSpace(q.Issuer)))
		{
			UpsertQuestPromise(state, item3, "broken", state.Calendar.Day);
		}
	}

	public string BuildImportantMemoryBlock(SaveState state, string npcName, string playerText, int day, int topK = 3, int charCap = 380)
	{
		List<ImportantMemoryEntry> topImportantMemories = GetTopImportantMemories(state, npcName, playerText, day, topK);
		if (topImportantMemories.Count == 0)
		{
			return string.Empty;
		}
		foreach (ImportantMemoryEntry item in topImportantMemories)
		{
			item.LastReferencedDay = day;
		}
		List<string> parts = topImportantMemories.Select((ImportantMemoryEntry memory) =>
		{
			string text = (memory.Category.Equals("promise", StringComparison.OrdinalIgnoreCase) ? ("Promise[" + memory.Status + "]") : (UppercaseFirst(memory.Category) + "[" + memory.Status + "]"));
			return text + ": " + memory.Summary;
		}).ToList();
		return JoinWithinCap("NPC_IMPORTANT_MEMORY[" + npcName + "]: ", parts, charCap);
	}

	public string BuildMemoryBlock(SaveState state, string npcName, string playerText, int day, int topK = 4, int charCap = 700)
	{
		NpcMemoryProfile profile = GetProfile(state, npcName);
		HashSet<string> tags = ExtractTags(playerText).ToHashSet(StringComparer.OrdinalIgnoreCase);
		List<string> first = (from x in (from x in profile.RecentTurns.Select((NpcMemoryTurn turn, int index) => new
				{
					turn = turn,
					index = index,
					score = ScoreTurn(turn, tags, day)
				})
				orderby x.score descending, x.turn.Day descending, x.index descending
				select x).Take(3)
			select string.IsNullOrWhiteSpace(x.turn.NpcText) ? ("Recent: Player said '" + TrimForPrompt(x.turn.PlayerText, 70) + "'.") : $"Recent: Player '{TrimForPrompt(x.turn.PlayerText, 50)}' / NPC '{TrimForPrompt(x.turn.NpcText, 50)}'.").ToList();
		List<string> second = (from x in (from f in profile.Facts
				select new
				{
					f = f,
					score = ScoreFact(f, tags, day)
				} into x
				orderby x.score descending, x.f.Day descending, x.f.Weight descending
				select x).Take(topK)
			select "Fact: " + x.f.Text).ToList();
		List<string> list = first.Concat(second).ToList();
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return JoinWithinCap("NPC_MEMORY[" + npcName + "]: ", list, charCap);
	}

	public bool HasDurableHistory(SaveState state, string npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return false;
		}
		if (!state.NpcMemory.Profiles.TryGetValue(npcName, out NpcMemoryProfile value) || value == null)
		{
			return false;
		}
		return value.ImportantMemories.Count > 0 || value.RecentTurns.Count > 0 || value.Facts.Count > 0;
	}

	public bool TryBuildGreetingCue(SaveState state, string npcName, int day, out string greeting)
	{
		greeting = string.Empty;
		ImportantMemoryEntry importantMemoryEntry = GetTopImportantMemories(state, npcName, "remember", day, 1).FirstOrDefault();
		if (importantMemoryEntry == null)
		{
			return false;
		}
		importantMemoryEntry.LastReferencedDay = day;
		string category = importantMemoryEntry.Category;
		if (1 == 0)
		{
		}
		string text;
		switch (category)
		{
		case "promise":
			if (importantMemoryEntry.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
			{
				text = "I haven't forgotten what we agreed to.";
				break;
			}
			if (!importantMemoryEntry.Status.Equals("broken", StringComparison.OrdinalIgnoreCase))
			{
				goto default;
			}
			text = "What happened between us is still on my mind.";
			break;
		case "secret":
			text = "What you told me is still safe with me.";
			break;
		case "preference":
			text = "I still remember what matters to you.";
			break;
		case "relationship":
			text = "I've still been thinking about where things stand between us.";
			break;
		default:
			text = EnsureSentenceTerminal(TrimForPrompt(importantMemoryEntry.Summary, 90));
			break;
		}
		if (1 == 0)
		{
		}
		greeting = text;
		return !string.IsNullOrWhiteSpace(greeting);
	}

	public bool TryBuildGroundedReply(SaveState state, string npcName, int day, out string reply)
	{
		reply = string.Empty;
		ImportantMemoryEntry importantMemoryEntry = GetTopImportantMemories(state, npcName, "remember last time", day, 1).FirstOrDefault();
		if (importantMemoryEntry == null)
		{
			return false;
		}
		importantMemoryEntry.LastReferencedDay = day;
		string category = importantMemoryEntry.Category;
		if (1 == 0)
		{
		}
		string text;
		if (!(category == "promise"))
		{
			if (!(category == "secret"))
			{
				goto IL_00be;
			}
			text = "What you trusted me with is still between us.";
		}
		else if (importantMemoryEntry.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
		{
			text = "I still remember what we agreed on.";
		}
		else if (importantMemoryEntry.Status.Equals("kept", StringComparison.OrdinalIgnoreCase))
		{
			text = "You kept your word, and I remember that.";
		}
		else
		{
			if (!importantMemoryEntry.Status.Equals("broken", StringComparison.OrdinalIgnoreCase))
			{
				goto IL_00be;
			}
			text = "I haven't forgotten that promise fell through.";
		}
		goto IL_00d3;
		IL_00be:
		text = EnsureSentenceTerminal(TrimForPrompt(importantMemoryEntry.Summary, 96));
		goto IL_00d3;
		IL_00d3:
		if (1 == 0)
		{
		}
		reply = text;
		return !string.IsNullOrWhiteSpace(reply);
	}

	public string DumpNpcMemory(SaveState state, string npcName)
	{
		NpcMemoryProfile profile = GetProfile(state, npcName);
		string value = string.Join(" | ", from f in profile.Facts.Take(4)
			select f.Text);
		string value2 = string.Join(" | ", from m in profile.ImportantMemories.Take(3)
			select $"{m.Category}:{m.Status}:{m.Summary}");
		return $"NPC memory {npcName}: important={profile.ImportantMemories.Count}, facts={profile.Facts.Count}, turns={profile.RecentTurns.Count}, important_sample=[{value2}], fact_sample=[{value}]";
	}

	private void UpsertQuestPromise(SaveState state, QuestEntry quest, string status, int day)
	{
		if (!string.IsNullOrWhiteSpace(quest.Issuer) && !string.IsNullOrWhiteSpace(quest.QuestId))
		{
			if (1 == 0)
			{
			}
			string text;
			if (status == "kept")
			{
				text = "Player kept the request '" + QuestTextHelper.BuildQuestTitle(quest) + "'.";
			}
			else
			{
				text = ((!(status == "broken")) ? ("Player agreed to help with '" + QuestTextHelper.BuildQuestTitle(quest) + "'.") : ("Player failed the request '" + QuestTextHelper.BuildQuestTitle(quest) + "'."));
			}
			if (1 == 0)
			{
			}
			string summary = text;
			UpsertImportantMemory(state, quest.Issuer, "quest:" + quest.QuestId, "promise", summary, 4, day, "npc_only", status, "quest", quest.QuestId, string.Empty, quest.Summary, ExtractTags($"{quest.Summary} {quest.TargetItem} {quest.TemplateId}").ToArray());
		}
	}

	public void UpsertImportantMemory(SaveState state, string npcName, string memoryId, string category, string summary, int importance, int day, string visibility, string status, string sourceRefKind, string sourceRefId, string sourceExchangeId, string evidenceSnippet, IEnumerable<string>? keywords = null)
	{
		if (!string.IsNullOrWhiteSpace(npcName) && !string.IsNullOrWhiteSpace(summary))
		{
			NpcMemoryProfile profile = GetProfile(state, npcName);
			string canonicalSummary = summary.Trim();
			string safeCategory = NormalizeCategory(category);
			string status2 = NormalizeStatus(status);
			string visibility2 = NormalizeVisibility(visibility, safeCategory);
			string[] keywords2 = (keywords ?? ExtractTags(canonicalSummary)).Where((string k) => !string.IsNullOrWhiteSpace(k)).Distinct(StringComparer.OrdinalIgnoreCase).Take(18)
				.ToArray();
			ImportantMemoryEntry importantMemoryEntry = profile.ImportantMemories.FirstOrDefault((ImportantMemoryEntry memory) => (!string.IsNullOrWhiteSpace(memoryId) && memory.MemoryId.Equals(memoryId, StringComparison.OrdinalIgnoreCase)) || (!string.IsNullOrWhiteSpace(sourceRefId) && memory.SourceRefKind.Equals(sourceRefKind, StringComparison.OrdinalIgnoreCase) && memory.SourceRefId.Equals(sourceRefId, StringComparison.OrdinalIgnoreCase)) || (memory.Category.Equals(safeCategory, StringComparison.OrdinalIgnoreCase) && memory.Summary.Equals(canonicalSummary, StringComparison.OrdinalIgnoreCase)));
			if (importantMemoryEntry == null)
			{
				importantMemoryEntry = new ImportantMemoryEntry
				{
					MemoryId = (string.IsNullOrWhiteSpace(memoryId) ? $"{safeCategory}:{day}:{Math.Abs(canonicalSummary.GetHashCode()) % 100000}" : memoryId),
					CreatedDay = day
				};
				profile.ImportantMemories.Add(importantMemoryEntry);
			}
			importantMemoryEntry.Category = safeCategory;
			importantMemoryEntry.Summary = canonicalSummary;
			importantMemoryEntry.Importance = Math.Clamp(Math.Max(importantMemoryEntry.Importance, importance), 1, 5);
			importantMemoryEntry.Visibility = visibility2;
			importantMemoryEntry.Status = status2;
			importantMemoryEntry.SourceRefKind = (string.IsNullOrWhiteSpace(sourceRefKind) ? "chat_rule" : sourceRefKind.Trim());
			importantMemoryEntry.SourceRefId = sourceRefId?.Trim() ?? string.Empty;
			importantMemoryEntry.SourceExchangeId = sourceExchangeId?.Trim() ?? string.Empty;
			importantMemoryEntry.EvidenceSnippet = TrimForPrompt(evidenceSnippet, 120);
			importantMemoryEntry.Keywords = keywords2;
			importantMemoryEntry.LastUpdatedDay = day;
			importantMemoryEntry.LastReferencedDay = Math.Max(importantMemoryEntry.LastReferencedDay, day);
			profile.LastUpdatedDay = day;
			Prune(profile);
		}
	}

	private List<ImportantMemoryEntry> GetTopImportantMemories(SaveState state, string npcName, string playerText, int day, int topK)
	{
		NpcMemoryProfile profile = GetProfile(state, npcName);
		HashSet<string> tags = ExtractTags(playerText).ToHashSet(StringComparer.OrdinalIgnoreCase);
		string lowerPrompt = (playerText ?? string.Empty).Trim().ToLowerInvariant();
		return (from x in (from memory in profile.ImportantMemories
				select new
				{
					memory = memory,
					score = ScoreImportantMemory(memory, tags, lowerPrompt, day)
				} into x
				orderby x.score descending, x.memory.LastUpdatedDay descending, x.memory.CreatedDay descending
				select x).Take(topK)
			select x.memory).ToList();
	}

	private static int ScoreFact(NpcMemoryFact fact, HashSet<string> tags, int day)
	{
		int num = fact.Weight * 4;
		int num2 = Math.Max(0, day - fact.Day);
		num += Math.Max(0, 14 - num2);
		foreach (string tag in tags)
		{
			if (fact.Text.Contains(tag, StringComparison.OrdinalIgnoreCase))
			{
				num += 7;
			}
		}
		return num;
	}

	private static int ScoreTurn(NpcMemoryTurn turn, HashSet<string> tags, int day)
	{
		int num = Math.Max(0, day - turn.Day);
		int num2 = Math.Max(0, 18 - num);
		if (!string.IsNullOrWhiteSpace(turn.PlayerText) && !string.IsNullOrWhiteSpace(turn.NpcText))
		{
			num2 += 6;
		}
		foreach (string tag in tags)
		{
			if (turn.PlayerText.Contains(tag, StringComparison.OrdinalIgnoreCase) || turn.NpcText.Contains(tag, StringComparison.OrdinalIgnoreCase))
			{
				num2 += 6;
			}
		}
		return num2;
	}

	private static int ScoreImportantMemory(ImportantMemoryEntry memory, HashSet<string> tags, string promptLower, int day)
	{
		int num = Math.Max(0, day - Math.Max(memory.LastUpdatedDay, memory.CreatedDay));
		int num2 = memory.Importance * 10 + Math.Max(0, 28 - num);
		foreach (string tag in tags)
		{
			if (memory.Summary.Contains(tag, StringComparison.OrdinalIgnoreCase) || memory.Keywords.Any((string keyword) => keyword.Equals(tag, StringComparison.OrdinalIgnoreCase)))
			{
				num2 += 9;
			}
		}
		if (promptLower.Contains("remember", StringComparison.Ordinal))
		{
			num2 += 4;
		}
		if (promptLower.Contains("promise", StringComparison.Ordinal) && memory.Category.Equals("promise", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 14;
		}
		if ((promptLower.Contains("secret", StringComparison.Ordinal) || promptLower.Contains("between us", StringComparison.Ordinal)) && memory.Category.Equals("secret", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 16;
		}
		if ((promptLower.Contains("like", StringComparison.Ordinal) || promptLower.Contains("prefer", StringComparison.Ordinal)) && memory.Category.Equals("preference", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 10;
		}
		if (memory.Status.Equals("active", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 4;
		}
		if (memory.Visibility.Equals("private", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 2;
		}
		return num2;
	}

	private static string NormalizeCategory(string? category)
	{
		string text = (category ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result;
		switch (text)
		{
		case "preference":
		case "pref":
			result = "preference";
			break;
		case "promise":
			result = "promise";
			break;
		case "secret":
			result = "secret";
			break;
		case "relationship":
		case "rel":
			result = "relationship";
			break;
		default:
			result = "event";
			break;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static string NormalizeVisibility(string? visibility, string category)
	{
		string text = (visibility ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return category.Equals("secret", StringComparison.OrdinalIgnoreCase) ? "private" : "npc_only";
		}
		if (1 == 0)
		{
		}
		string result;
		if (text == "private")
		{
			result = "private";
		}
		else
		{
			result = ((!(text == "shareable")) ? "npc_only" : "shareable");
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static string NormalizeStatus(string? status)
	{
		string text = (status ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"kept" => "kept", 
			"broken" => "broken", 
			"resolved" => "resolved", 
			_ => "active", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string DetectConversationCategory(string text)
	{
		if (ContainsAny(text, SecretPhrases))
		{
			return "secret";
		}
		if (ContainsAny(text, PromisePhrases))
		{
			return "promise";
		}
		if (ContainsAny(text, PreferencePhrases))
		{
			return "preference";
		}
		if (text.Contains("trust", StringComparison.OrdinalIgnoreCase) || text.Contains("upset", StringComparison.OrdinalIgnoreCase) || text.Contains("relationship", StringComparison.OrdinalIgnoreCase))
		{
			return "relationship";
		}
		return "event";
	}

	private static string BuildConversationSummary(string npcName, string category, string playerText, string npcText)
	{
		string text = ((!string.IsNullOrWhiteSpace(playerText)) ? playerText : npcText);
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = TrimForPrompt(text, 110);
		if (1 == 0)
		{
		}
		string result = category switch
		{
			"secret" => "Shared a private confidence: " + text2, 
			"promise" => "A promise was made: " + text2, 
			"preference" => "Shared a personal preference: " + text2, 
			"relationship" => "A meaningful personal moment came up: " + text2, 
			_ => text2, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string BuildImportantMemorySummary(string npcName, string category, string text)
	{
		if (1 == 0)
		{
		}
		string result = category switch
		{
			"secret" => "Private confidence: " + TrimForPrompt(text, 110), 
			"promise" => "Promise in conversation: " + TrimForPrompt(text, 110), 
			"preference" => "Preference noted: " + TrimForPrompt(text, 110), 
			"relationship" => "Relationship signal: " + TrimForPrompt(text, 110), 
			_ => TrimForPrompt(text, 110), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string JoinWithinCap(string prefix, IEnumerable<string> parts, int charCap)
	{
		string text = prefix ?? string.Empty;
		StringBuilder stringBuilder = new StringBuilder(text);
		foreach (string item in parts.Where((string p) => !string.IsNullOrWhiteSpace(p)))
		{
			string text2 = ((stringBuilder.Length == text.Length) ? string.Empty : " ");
			if (stringBuilder.Length + text2.Length + item.Length > charCap)
			{
				break;
			}
			stringBuilder.Append(text2);
			stringBuilder.Append(item);
		}
		return (stringBuilder.Length == text.Length) ? string.Empty : stringBuilder.ToString();
	}

	private static string TrimForPrompt(string? text, int max)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = Regex.Replace(text.Trim(), "\\s+", " ", RegexOptions.CultureInvariant);
		return (text2.Length > max) ? (text2.Substring(0, max) + "...") : text2;
	}

	private static string EnsureSentenceTerminal(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		return (text.EndsWith(".", StringComparison.Ordinal) || text.EndsWith("!", StringComparison.Ordinal) || text.EndsWith("?", StringComparison.Ordinal)) ? text : (text + ".");
	}

	private static string UppercaseFirst(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		return char.ToUpperInvariant(value[0]) + value.Substring(1, value.Length - 1);
	}

	private static bool ContainsAny(string text, IEnumerable<string> phrases)
	{
		foreach (string phrase in phrases)
		{
			if (!string.IsNullOrWhiteSpace(phrase) && text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static IEnumerable<string> ExtractTags(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			yield break;
		}
		foreach (Match match in Regex.Matches(text.ToLowerInvariant(), "[\\p{L}\\p{N}][\\p{L}\\p{N}_'-]{2,}", RegexOptions.CultureInvariant))
		{
			string token = match.Value.Trim('\'', '"', '.', ',', '!', '?', ';', ':');
			if (token.Length >= 3)
			{
				yield return token;
			}
		}
	}

	private static NpcMemoryProfile GetProfile(SaveState state, string npcName)
	{
		if (!state.NpcMemory.Profiles.TryGetValue(npcName, out NpcMemoryProfile value))
		{
			string text = state.NpcMemory.Profiles.Keys.FirstOrDefault((string key) => string.Equals(key, npcName, StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrWhiteSpace(text) && state.NpcMemory.Profiles.TryGetValue(text, out value))
			{
				return value;
			}
			value = new NpcMemoryProfile();
			state.NpcMemory.Profiles[npcName] = value;
		}
		return value;
	}

	private static void Prune(NpcMemoryProfile profile)
	{
		if (profile.Facts.Count > 200)
		{
			profile.Facts = (from f in profile.Facts
				orderby f.Weight descending, f.Day descending
				select f).Take(200).ToList();
		}
		if (profile.ImportantMemories.Count > 64)
		{
			profile.ImportantMemories = (from memory in profile.ImportantMemories
				orderby memory.Importance descending, memory.LastUpdatedDay descending, memory.LastReferencedDay descending
				select memory).Take(64).ToList();
		}
		if (profile.RecentTurns.Count > 40)
		{
			profile.RecentTurns = profile.RecentTurns.TakeLast(40).ToList();
		}
	}
}
