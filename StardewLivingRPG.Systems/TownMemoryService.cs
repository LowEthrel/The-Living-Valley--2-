using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class TownMemoryService
{
	private static readonly string[] DefaultTownNpcRoster = new string[39]
	{
		"Lewis", "Pierre", "Robin", "Abigail", "Alex", "Caroline", "Clint", "Demetrius", "Dwarf", "Elliott",
		"Emily", "Evelyn", "George", "Gil", "Gunther", "Gus", "Haley", "Harvey", "Jas", "Jodi",
		"Kent", "Krobus", "Leah", "Leo", "Linus", "Marnie", "Marlon", "Maru", "Morris", "Pam",
		"Penny", "Qi", "Sam", "Sandy", "Sebastian", "Shane", "Vincent", "Willy", "Wizard"
	};

	public string RecordEvent(SaveState state, string kind, string summary, string location, int day, int severity, string visibility, string sourceNpc = "", params string[] tags)
	{
		if (string.IsNullOrWhiteSpace(summary))
		{
			return string.Empty;
		}
		string normalizedKind = (kind ?? string.Empty).Trim();
		string normalizedSummary = summary.Trim();
		string normalizedLocation = (string.IsNullOrWhiteSpace(location) ? "Town" : location.Trim());
		string[] normalizedTags = tags?.Where((string t) => !string.IsNullOrWhiteSpace(t)).Select((string t) => t.Trim().ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase)
			.ToArray() ?? Array.Empty<string>();
		HashSet<string> incomingSummaryTokens = BuildSemanticTokenSet(normalizedSummary);
		TownMemoryEvent townMemoryEvent = state.TownMemory.Events.FirstOrDefault((TownMemoryEvent e) => IsSemanticallyDuplicateEvent(e, normalizedKind, normalizedSummary, normalizedLocation, day, normalizedTags, incomingSummaryTokens));
		if (townMemoryEvent != null)
		{
			return townMemoryEvent.EventId;
		}
		TownMemoryEvent townMemoryEvent2 = new TownMemoryEvent
		{
			EventId = $"{normalizedKind}:{day}:{Math.Abs((normalizedSummary + normalizedLocation).GetHashCode()) % 100000}",
			Kind = normalizedKind,
			SourceNpc = (sourceNpc?.Trim() ?? string.Empty),
			Summary = normalizedSummary,
			Location = normalizedLocation,
			Day = day,
			Severity = Math.Clamp(severity, 1, 5),
			Visibility = (string.IsNullOrWhiteSpace(visibility) ? "local" : visibility),
			Tags = normalizedTags,
			MentionBudget = 4
		};
		state.TownMemory.Events.Add(townMemoryEvent2);
		PropagateEvent(state, townMemoryEvent2, sourceNpc ?? string.Empty);
		if (state.TownMemory.Events.Count > 300)
		{
			state.TownMemory.Events = state.TownMemory.Events.TakeLast(300).ToList();
		}
		return townMemoryEvent2.EventId;
	}

	public string SpreadRumor(SaveState state, string sourceNpc, string topic, string targetGroup, float confidence, int day, string location, string originKind = "npc", string directRecipientNpc = "")
	{
		if (string.IsNullOrWhiteSpace(topic))
		{
			return string.Empty;
		}
		string normalizedTopic = topic.Trim();
		string normalizedLocation = (string.IsNullOrWhiteSpace(location) ? "Town" : location.Trim());
		string text = (string.IsNullOrWhiteSpace(targetGroup) ? "town" : targetGroup.Trim());
		string originKind2 = (string.IsNullOrWhiteSpace(originKind) ? "npc" : originKind.Trim().ToLowerInvariant());
		string sourceNpc2 = NormalizeNpcNameForKnowledge(sourceNpc);
		string directRecipientNpc2 = NormalizeNpcNameForKnowledge(directRecipientNpc);
		string[] rumorTags = (from tag in new string[3] { "rumor", "gossip", text }
			where !string.IsNullOrWhiteSpace(tag)
			select tag.Trim().ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		HashSet<string> incomingSummaryTokens = BuildSemanticTokenSet(normalizedTopic);
		TownMemoryEvent townMemoryEvent = state.TownMemory.Events.FirstOrDefault((TownMemoryEvent e) => e != null && string.Equals(e.Kind, "rumor", StringComparison.OrdinalIgnoreCase) && IsSemanticallyDuplicateEvent(e, "rumor", normalizedTopic, normalizedLocation, day, rumorTags, incomingSummaryTokens));
		if (townMemoryEvent != null)
		{
			SeedRumorKnowledge(state, townMemoryEvent, day, sourceNpc2, directRecipientNpc2);
			return townMemoryEvent.EventId;
		}
		TownMemoryEvent townMemoryEvent2 = new TownMemoryEvent
		{
			EventId = $"rumor:{day}:{Math.Abs((normalizedTopic + text + normalizedLocation).GetHashCode()) % 100000}",
			Kind = "rumor",
			SourceNpc = sourceNpc2,
			OriginKind = originKind2,
			Summary = normalizedTopic,
			Location = normalizedLocation,
			Day = day,
			Severity = ((confidence >= 0.8f) ? 3 : 2),
			Visibility = "local",
			TargetGroup = text,
			Confidence = Math.Clamp(confidence, 0f, 1f),
			Tags = rumorTags,
			MentionBudget = 5
		};
		state.TownMemory.Events.Add(townMemoryEvent2);
		SeedRumorKnowledge(state, townMemoryEvent2, day, sourceNpc2, directRecipientNpc2);
		if (state.TownMemory.Events.Count > 300)
		{
			state.TownMemory.Events = state.TownMemory.Events.TakeLast(300).ToList();
		}
		return townMemoryEvent2.EventId;
	}

	public int SeedImmediateKnowledge(SaveState state, string eventId, IEnumerable<string> npcNames, int learnedDay, string angle = "family-circle")
	{
		if (string.IsNullOrWhiteSpace(eventId) || npcNames == null)
		{
			return 0;
		}
		int num = 0;
		foreach (string npcName in npcNames)
		{
			string text = NormalizeNpcNameForKnowledge(npcName);
			if (!string.IsNullOrWhiteSpace(text) && SetKnowledgeEntry(state, text, eventId, Math.Max(1, learnedDay), string.IsNullOrWhiteSpace(angle) ? "family-circle" : angle.Trim()))
			{
				num++;
			}
		}
		return num;
	}

	public int PropagateTaggedEventsByDay(SaveState state, string tag, int day, int maxNewNpcsPerEvent = 4)
	{
		if (string.IsNullOrWhiteSpace(tag))
		{
			return 0;
		}
		string normalizedTag = tag.Trim().ToLowerInvariant();
		if (maxNewNpcsPerEvent <= 0)
		{
			maxNewNpcsPerEvent = 1;
		}
		List<TownMemoryEvent> list = (from ev in state.TownMemory.Events
			where ev != null && ev.Day < day && day - ev.Day <= 21 && ev.Tags.Any((string t) => string.Equals(t, normalizedTag, StringComparison.OrdinalIgnoreCase))
			orderby ev.Day
			select ev).ThenBy((TownMemoryEvent ev) => ev.EventId, StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count == 0)
		{
			return 0;
		}
		int num = 0;
		foreach (TownMemoryEvent item in list)
		{
			int num2 = 0;
			IOrderedEnumerable<string> orderedEnumerable = BuildPropagationTargetNpcList(state, DefaultTownNpcRoster, item.SourceNpc).OrderBy((string npc) => npc, StringComparer.OrdinalIgnoreCase);
			foreach (string item2 in orderedEnumerable)
			{
				if (num2 >= maxNewNpcsPerEvent)
				{
					break;
				}
				if (SetKnowledgeEntry(state, item2, item.EventId, day, "town-talk", item.SourceNpc))
				{
					num2++;
					num++;
				}
			}
		}
		return num;
	}

	public int TryShareRumorBetweenNpcs(SaveState state, string speakerNpc, string listenerNpc, int day, int maxRumors = 1)
	{
		string text = NormalizeNpcNameForKnowledge(speakerNpc);
		string text2 = NormalizeNpcNameForKnowledge(listenerNpc);
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2) || string.Equals(text, text2, StringComparison.OrdinalIgnoreCase) || !state.TownMemory.KnowledgeByNpc.TryGetValue(text, out NpcTownKnowledge speakerKnowledge))
		{
			return 0;
		}
		state.TownMemory.KnowledgeByNpc.TryGetValue(text2, out NpcTownKnowledge value);
		int num = Math.Max(1, maxRumors);
		int num2 = 0;
		foreach (TownMemoryEvent item in from ev in state.TownMemory.Events.Where(EventIsRumor)
			orderby ScoreRumorForSharing(ev, speakerKnowledge, day) descending
			select ev)
		{
			if (num2 >= num)
			{
				break;
			}
			if (speakerKnowledge.ByEventId.TryGetValue(item.EventId, out TownKnowledgeEntry value2) && value2.Knows && (value == null || !value.ByEventId.TryGetValue(item.EventId, out TownKnowledgeEntry value3) || !value3.Knows) && SetKnowledgeEntry(state, text2, item.EventId, day, "heard-directly", text))
			{
				num2++;
			}
		}
		return num2;
	}

	public string BuildTownMemoryBlock(SaveState state, string npcName, string playerText, int day, int maxChars = 280)
	{
		if (!state.TownMemory.KnowledgeByNpc.TryGetValue(npcName, out NpcTownKnowledge value))
		{
			return string.Empty;
		}
		HashSet<string> hashSet = ExtractTags(playerText).ToHashSet(StringComparer.OrdinalIgnoreCase);
		int currentTimeOfDay = Game1.timeOfDay;
		List<(TownMemoryEvent, TownKnowledgeEntry, int)> list = new List<(TownMemoryEvent, TownKnowledgeEntry, int)>();
		foreach (TownMemoryEvent @event in state.TownMemory.Events)
		{
			if (!value.ByEventId.TryGetValue(@event.EventId, out TownKnowledgeEntry value2) || !value2.Knows || value2.MentionCount >= @event.MentionBudget || (day - value2.LastMentionDay < 2 && value2.LastMentionDay > 0) || @event.Day > day + 2)
			{
				continue;
			}
			int num = Math.Abs(day - @event.Day);
			int num2 = Math.Max(0, 10 - num);
			int num3 = @event.Severity * 6 + num2;
			if (string.Equals(@event.Kind, "pass_out", StringComparison.OrdinalIgnoreCase))
			{
				num3 += 8;
			}
			if (@event.Tags.Any((string a) => string.Equals(a, "player", StringComparison.OrdinalIgnoreCase)))
			{
				num3 += 4;
			}
			if (TownEventTemporalHelper.IsUpcoming(@event, day, currentTimeOfDay))
			{
				num3 -= 2;
			}
			foreach (string tag in hashSet)
			{
				if (@event.Summary.Contains(tag, StringComparison.OrdinalIgnoreCase) || @event.Tags.Any((string t) => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)))
				{
					num3 += 5;
				}
			}
			list.Add((@event, value2, num3));
		}
		List<(TownMemoryEvent, TownKnowledgeEntry, int)> list2 = list.OrderByDescending(((TownMemoryEvent Ev, TownKnowledgeEntry K, int Score) c) => c.Score).Take(2).ToList();
		if (list2.Count == 0)
		{
			return string.Empty;
		}
		foreach (var item in list2)
		{
			item.Item2.MentionCount++;
			item.Item2.LastMentionDay = day;
		}
		string text = string.Join(" ", list2.Select(((TownMemoryEvent Ev, TownKnowledgeEntry K, int Score) t) =>
		{
			string value3 = TownEventTemporalHelper.BuildTemporalLabel(t.Ev, day, currentTimeOfDay);
			return $"[{value3}] {t.Ev.Summary} (known to {npcName}; {t.K.Angle}).";
		}));
		string text2 = "TOWN_MEMORY_FOR_" + npcName.ToUpperInvariant() + ": " + text;
		return (text2.Length > maxChars) ? text2.Substring(0, maxChars) : text2;
	}

	public string BuildRumorBlock(SaveState state, string npcName, string playerText, int day, int maxChars = 240)
	{
		if (!state.TownMemory.KnowledgeByNpc.TryGetValue(npcName, out NpcTownKnowledge value))
		{
			return string.Empty;
		}
		bool flag = IsRumorPromptLikely(playerText);
		HashSet<string> hashSet = ExtractTags(playerText).ToHashSet(StringComparer.OrdinalIgnoreCase);
		List<(TownMemoryEvent, TownKnowledgeEntry, int)> list = new List<(TownMemoryEvent, TownKnowledgeEntry, int)>();
		foreach (TownMemoryEvent item in state.TownMemory.Events.Where(EventIsRumor))
		{
			if (!value.ByEventId.TryGetValue(item.EventId, out TownKnowledgeEntry value2) || !value2.Knows || day - item.Day > 14)
			{
				continue;
			}
			int num = (int)Math.Round(item.Confidence * 10f) + item.Severity * 4 - Math.Max(0, day - item.Day);
			if (flag)
			{
				num += 8;
			}
			foreach (string tag in hashSet)
			{
				if (item.Summary.Contains(tag, StringComparison.OrdinalIgnoreCase) || item.Tags.Any((string existingTag) => string.Equals(existingTag, tag, StringComparison.OrdinalIgnoreCase)))
				{
					num += 4;
				}
			}
			list.Add((item, value2, num));
		}
		int count = ((!flag) ? 1 : 2);
		List<(TownMemoryEvent, TownKnowledgeEntry, int)> list2 = list.OrderByDescending(((TownMemoryEvent Ev, TownKnowledgeEntry Knowledge, int Score) candidate) => candidate.Score).Take(count).ToList();
		if (list2.Count == 0)
		{
			return string.Empty;
		}
		string value3 = string.Join(" ", list2.Select(((TownMemoryEvent Ev, TownKnowledgeEntry Knowledge, int Score) candidate) =>
		{
			string value4 = ((!string.IsNullOrWhiteSpace(candidate.Knowledge.LearnedFromNpc)) ? candidate.Knowledge.LearnedFromNpc : ((!string.IsNullOrWhiteSpace(candidate.Ev.SourceNpc)) ? candidate.Ev.SourceNpc : "town talk"));
			float confidence = candidate.Ev.Confidence;
			if (1 == 0)
			{
			}
			string text2 = ((confidence >= 0.85f) ? "strong" : ((!(confidence >= 0.6f)) ? "uncertain" : "plausible"));
			if (1 == 0)
			{
			}
			string value5 = text2;
			return $"[{value5}; from {value4}] {candidate.Ev.Summary}";
		}));
		string text = $"KNOWN_RUMORS[{npcName}]: {value3}.";
		return (text.Length > maxChars) ? text.Substring(0, maxChars) : text;
	}

	public bool TryMarkRumorToastShown(SaveState state, string eventId, int day)
	{
		if (string.IsNullOrWhiteSpace(eventId))
		{
			return false;
		}
		TownMemoryEvent townMemoryEvent = state.TownMemory.Events.FirstOrDefault((TownMemoryEvent existing) => existing != null && string.Equals(existing.EventId, eventId, StringComparison.OrdinalIgnoreCase) && EventIsRumor(existing));
		if (townMemoryEvent == null)
		{
			return false;
		}
		if (!string.Equals(townMemoryEvent.OriginKind, "npc", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (townMemoryEvent.ToastShownDay == day)
		{
			return false;
		}
		townMemoryEvent.ToastShownDay = day;
		return true;
	}

	public string DumpNpcTownMemory(SaveState state, string npcName)
	{
		if (!state.TownMemory.KnowledgeByNpc.TryGetValue(npcName, out NpcTownKnowledge value))
		{
			return "Town memory " + npcName + ": none";
		}
		int value2 = Enumerable.Count(value.ByEventId.Values, (TownKnowledgeEntry v) => v.Knows);
		return $"Town memory {npcName}: knownEvents={value2}";
	}

	private static void PropagateEvent(SaveState state, TownMemoryEvent ev, string sourceNpc)
	{
		List<string> list = BuildPropagationTargetNpcList(state, DefaultTownNpcRoster, sourceNpc);
		string text = NormalizeNpcNameForKnowledge(sourceNpc);
		foreach (string item in list)
		{
			bool flag = !string.IsNullOrWhiteSpace(text) && string.Equals(item, text, StringComparison.OrdinalIgnoreCase);
			bool knows = (ev.Visibility.Equals("public", StringComparison.OrdinalIgnoreCase) | flag) || item.Equals("Lewis", StringComparison.OrdinalIgnoreCase) || (Enumerable.Contains(ev.Tags, "mines") && (item.Equals("Robin", StringComparison.OrdinalIgnoreCase) || item.Equals("Linus", StringComparison.OrdinalIgnoreCase))) || EventMentionsNpc(ev, item) || ev.Severity >= 4;
			SaveState state2 = state;
			string npc = item;
			string eventId = ev.EventId;
			int day = ev.Day;
			string angle;
			if (item.Equals("Robin", StringComparison.OrdinalIgnoreCase))
			{
				angle = "concerned";
			}
			else
			{
				angle = (item.Equals("Lewis", StringComparison.OrdinalIgnoreCase) ? "official" : "town-talk");
			}
			SetKnowledgeEntry(state2, npc, eventId, day, angle, text, knows);
		}
	}

	private void SeedRumorKnowledge(SaveState state, TownMemoryEvent ev, int learnedDay, string sourceNpc, string directRecipientNpc)
	{
		if (!string.IsNullOrWhiteSpace(sourceNpc))
		{
			SetKnowledgeEntry(state, sourceNpc, ev.EventId, learnedDay, "source", sourceNpc);
		}
		if (!string.IsNullOrWhiteSpace(directRecipientNpc))
		{
			SetKnowledgeEntry(state, directRecipientNpc, ev.EventId, learnedDay, "heard-directly", sourceNpc);
		}
		if (!string.Equals(ev.OriginKind, "npc", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		int num = 0;
		foreach (string item in BuildRumorSeedNpcList(state, ev, sourceNpc, directRecipientNpc))
		{
			if (num >= 3)
			{
				break;
			}
			if (SetKnowledgeEntry(state, item, ev.EventId, learnedDay, "town-talk", sourceNpc))
			{
				num++;
			}
		}
	}

	private static IEnumerable<string> BuildRumorSeedNpcList(SaveState state, TownMemoryEvent ev, string sourceNpc, string directRecipientNpc)
	{
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		List<string> candidates = new List<string>();
		foreach (string rumorTargetGroupAnchor in GetRumorTargetGroupAnchors(ev.TargetGroup))
		{
			AddCandidate(rumorTargetGroupAnchor);
		}
		if (!string.IsNullOrWhiteSpace(ev.Location))
		{
			foreach (GameLocation location in Game1.locations)
			{
				if (!string.Equals((location != null) ? location.Name : null, ev.Location, StringComparison.OrdinalIgnoreCase) || location?.characters == null)
				{
					continue;
				}
				foreach (NPC character in location.characters)
				{
					AddCandidate((character != null) ? ((Character)character).Name : null);
				}
			}
		}
		foreach (string item in BuildPropagationTargetNpcList(state, DefaultTownNpcRoster, sourceNpc))
		{
			if (EventMentionsNpc(ev, item))
			{
				AddCandidate(item);
			}
		}
		return candidates;
		void AddCandidate(string? rawNpc)
		{
			string text = NormalizeNpcNameForKnowledge(rawNpc);
			if (!string.IsNullOrWhiteSpace(text) && !string.Equals(text, sourceNpc, StringComparison.OrdinalIgnoreCase) && !string.Equals(text, directRecipientNpc, StringComparison.OrdinalIgnoreCase) && seen.Add(text))
			{
				candidates.Add(text);
			}
		}
	}

	private static IEnumerable<string> GetRumorTargetGroupAnchors(string? targetGroup)
	{
		string text = (targetGroup ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string[] result = text switch
		{
			"shopkeepers_guild" => new string[6] { "Pierre", "Caroline", "Gus", "Robin", "Clint", "Morris" }, 
			"farmers_circle" => new string[6] { "Pierre", "Robin", "Marnie", "Lewis", "Caroline", "Jodi" }, 
			"adventurers_club" => new string[5] { "Marlon", "Gil", "Clint", "Linus", "Sebastian" }, 
			"nature_keepers" => new string[5] { "Linus", "Leah", "Demetrius", "Caroline", "Wizard" }, 
			"household" => new string[8] { "Robin", "Demetrius", "Sebastian", "Maru", "Jodi", "Kent", "Sam", "Vincent" }, 
			_ => Array.Empty<string>(), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static bool SetKnowledgeEntry(SaveState state, string npc, string eventId, int learnedDay, string angle, string learnedFromNpc = "", bool knows = true)
	{
		if (string.IsNullOrWhiteSpace(npc) || string.IsNullOrWhiteSpace(eventId))
		{
			return false;
		}
		if (!state.TownMemory.KnowledgeByNpc.TryGetValue(npc, out NpcTownKnowledge value))
		{
			string text = state.TownMemory.KnowledgeByNpc.Keys.FirstOrDefault((string key) => string.Equals(key, npc, StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrWhiteSpace(text) && state.TownMemory.KnowledgeByNpc.TryGetValue(text, out value))
			{
				npc = text;
			}
		}
		if (value == null)
		{
			value = new NpcTownKnowledge();
			state.TownMemory.KnowledgeByNpc[npc] = value;
		}
		if (value.ByEventId.TryGetValue(eventId, out TownKnowledgeEntry value2) && value2.Knows == knows && value2.LearnedDay <= learnedDay && string.Equals(value2.Angle, angle, StringComparison.OrdinalIgnoreCase) && string.Equals(value2.LearnedFromNpc ?? string.Empty, learnedFromNpc ?? string.Empty, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		value.ByEventId[eventId] = new TownKnowledgeEntry
		{
			Knows = knows,
			LearnedDay = Math.Max(1, learnedDay),
			MentionCount = (value2?.MentionCount ?? 0),
			LastMentionDay = (value2?.LastMentionDay ?? 0),
			Angle = (string.IsNullOrWhiteSpace(angle) ? "town-talk" : angle.Trim()),
			LearnedFromNpc = (learnedFromNpc?.Trim() ?? string.Empty)
		};
		return true;
	}

	private static bool EventIsRumor(TownMemoryEvent? ev)
	{
		return ev != null && string.Equals(ev.Kind, "rumor", StringComparison.OrdinalIgnoreCase);
	}

	private static int ScoreRumorForSharing(TownMemoryEvent ev, NpcTownKnowledge speakerKnowledge, int day)
	{
		speakerKnowledge.ByEventId.TryGetValue(ev.EventId, out TownKnowledgeEntry value);
		int num = Math.Max(0, day - ev.Day);
		int num2 = value?.MentionCount ?? 0;
		return (int)Math.Round(ev.Confidence * 12f) + ev.Severity * 3 - num - num2;
	}

	private static bool IsRumorPromptLikely(string? playerText)
	{
		if (string.IsNullOrWhiteSpace(playerText))
		{
			return false;
		}
		string text = playerText.Trim().ToLowerInvariant();
		return text.Contains("rumor", StringComparison.Ordinal) || text.Contains("rumour", StringComparison.Ordinal) || text.Contains("gossip", StringComparison.Ordinal) || text.Contains("heard", StringComparison.Ordinal) || text.Contains("whisper", StringComparison.Ordinal) || text.Contains("talking about", StringComparison.Ordinal);
	}

	private static bool EventMentionsNpc(TownMemoryEvent ev, string npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return false;
		}
		return ev.Summary.Contains(npcName, StringComparison.OrdinalIgnoreCase) || ev.Location.Contains(npcName, StringComparison.OrdinalIgnoreCase) || ev.Tags.Any((string tag) => tag.Contains(npcName, StringComparison.OrdinalIgnoreCase) || npcName.Contains(tag, StringComparison.OrdinalIgnoreCase));
	}

	private static List<string> BuildPropagationTargetNpcList(SaveState state, IEnumerable<string> baseline, string? sourceNpcName)
	{
		List<string> merged = new List<string>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string item in baseline)
		{
			AddNpcName(item);
		}
		AddNpcName(sourceNpcName);
		foreach (string key in state.TownMemory.KnowledgeByNpc.Keys)
		{
			AddNpcName(key);
		}
		foreach (string key2 in state.Social.NpcReputation.Keys)
		{
			AddNpcName(key2);
		}
		foreach (string item2 in state.Quests.Active.Select((QuestEntry q) => q.Issuer))
		{
			AddNpcName(item2);
		}
		foreach (string item3 in state.Quests.Available.Select((QuestEntry q) => q.Issuer))
		{
			AddNpcName(item3);
		}
		foreach (string item4 in state.Quests.Completed.Select((QuestEntry q) => q.Issuer))
		{
			AddNpcName(item4);
		}
		foreach (string item5 in state.Quests.Failed.Select((QuestEntry q) => q.Issuer))
		{
			AddNpcName(item5);
		}
		try
		{
			foreach (GameLocation location in Game1.locations)
			{
				if (location?.characters == null)
				{
					continue;
				}
				foreach (NPC character in location.characters)
				{
					AddNpcName((character != null) ? ((Character)character).Name : null);
					AddNpcName((character != null) ? ((Character)character).displayName : null);
				}
			}
		}
		catch
		{
		}
		return merged;
		void AddNpcName(string? raw)
		{
			string text = NormalizeNpcNameForKnowledge(raw);
			if (!string.IsNullOrWhiteSpace(text) && seen.Add(text))
			{
				merged.Add(text);
			}
		}
	}

	private static string NormalizeNpcNameForKnowledge(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return string.Empty;
		}
		string text = raw.Trim();
		if (text.Length == 0)
		{
			return string.Empty;
		}
		if (text.Length > 32 && text.Contains('-', StringComparison.Ordinal))
		{
			return string.Empty;
		}
		return text;
	}

	private static bool IsSemanticallyDuplicateEvent(TownMemoryEvent existing, string kind, string summary, string location, int day, string[] incomingTags, HashSet<string> incomingSummaryTokens)
	{
		if (!string.Equals(existing.Kind, kind, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (Math.Abs(existing.Day - day) > 1)
		{
			return false;
		}
		if (string.Equals(existing.Summary, summary, StringComparison.OrdinalIgnoreCase) && string.Equals(existing.Location, location, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		HashSet<string> left = BuildSemanticTokenSet(existing.Location);
		HashSet<string> right = BuildSemanticTokenSet(location);
		double num = ComputeJaccardSimilarity(left, right);
		if (num < 0.5)
		{
			return false;
		}
		HashSet<string> left2 = BuildSemanticTokenSet(existing.Summary);
		double num2 = ComputeJaccardSimilarity(left2, incomingSummaryTokens);
		if (num2 >= 0.65)
		{
			return true;
		}
		HashSet<string> left3 = new HashSet<string>(existing.Tags?.Select((string t) => (t ?? string.Empty).Trim().ToLowerInvariant()) ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
		HashSet<string> right2 = new HashSet<string>(incomingTags, StringComparer.OrdinalIgnoreCase);
		double num3 = ComputeJaccardSimilarity(left3, right2);
		return num2 >= 0.45 && num3 >= 0.5;
	}

	private static HashSet<string> BuildSemanticTokenSet(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}
		return (from token in value.ToLowerInvariant().Split(new char[17]
			{
				' ', ',', '.', '!', '?', ':', ';', '\'', '"', '\n',
				'\r', '\t', '-', '(', ')', '[', ']'
			}, StringSplitOptions.RemoveEmptyEntries)
			where token.Length >= 3
			select token).Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
	}

	private static double ComputeJaccardSimilarity(HashSet<string> left, HashSet<string> right)
	{
		if (left.Count == 0 || right.Count == 0)
		{
			return 0.0;
		}
		int num = Enumerable.Count(left, (string token) => right.Contains(token));
		int num2 = left.Count + right.Count - num;
		if (num2 <= 0)
		{
			return 0.0;
		}
		return (double)num / (double)num2;
	}

	private static IEnumerable<string> ExtractTags(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			yield break;
		}
		foreach (string item in (from t in text.ToLowerInvariant().Split(new char[12]
			{
				' ', ',', '.', '!', '?', ':', ';', '\'', '"', '\n',
				'\r', '\t'
			}, StringSplitOptions.RemoveEmptyEntries)
			where t.Length >= 4
			select t).Distinct())
		{
			yield return item;
		}
	}
}
