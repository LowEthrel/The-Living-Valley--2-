using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;

namespace StardewLivingRPG.State;

public static class StateStore
{
	private const string DataKey = "mx146323.StardewLivingRPG.SaveState";

	private const string LegacyDataKey = "mx146323.StardewLivingRPG/SaveState";

	private const string CurrentStateVersion = "0.5.0";

	private static readonly HashSet<string> ValidSeasons = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "spring", "summer", "fall", "winter" };

	public static SaveState LoadOrCreate(IModHelper helper, IMonitor monitor)
	{
		try
		{
			SaveState saveState = helper.Data.ReadSaveData<SaveState>("mx146323.StardewLivingRPG.SaveState");
			if (saveState != null)
			{
				return NormalizeAndMigrate(saveState, monitor);
			}
			try
			{
				saveState = helper.Data.ReadSaveData<SaveState>("mx146323.StardewLivingRPG/SaveState");
				if (saveState != null)
				{
					monitor.Log("Loaded save state from legacy key; writing future saves to the new valid key format.", (LogLevel)2);
					return NormalizeAndMigrate(saveState, monitor);
				}
			}
			catch
			{
			}
			return NormalizeAndMigrate(SaveState.CreateDefault(), monitor);
		}
		catch (Exception ex)
		{
			monitor.Log("Failed to load save state, using defaults: " + ex.Message, (LogLevel)3);
			return NormalizeAndMigrate(SaveState.CreateDefault(), monitor);
		}
	}

	public static void Save(IModHelper helper, SaveState state, IMonitor monitor)
	{
		try
		{
			helper.Data.WriteSaveData<SaveState>("mx146323.StardewLivingRPG.SaveState", state);
		}
		catch (Exception ex)
		{
			monitor.Log("Failed to save state: " + ex.Message, (LogLevel)4);
		}
	}

	private static SaveState NormalizeAndMigrate(SaveState state, IMonitor monitor)
	{
		if (state == null)
		{
			state = SaveState.CreateDefault();
		}
		bool flag = false;
		string value = (string.IsNullOrWhiteSpace(state.Version) ? "0.0.0" : state.Version.Trim());
		if (state.Config == null)
		{
			state.Config = new SaveConfig();
			flag = true;
		}
		if (state.Calendar == null)
		{
			state.Calendar = new CalendarState();
			flag = true;
		}
		if (state.Calendar.Day < 1)
		{
			state.Calendar.Day = 1;
			flag = true;
		}
		if (state.Calendar.Year < 1)
		{
			state.Calendar.Year = 1;
			flag = true;
		}
		if (string.IsNullOrWhiteSpace(state.Calendar.Season) || !ValidSeasons.Contains(state.Calendar.Season))
		{
			state.Calendar.Season = "spring";
			flag = true;
		}
		if (state.Economy == null)
		{
			state.Economy = new EconomyState();
			flag = true;
		}
		if (state.Economy.Crops == null)
		{
			state.Economy.Crops = new Dictionary<string, CropEconomyEntry>();
			flag = true;
		}
		if (state.Economy.MarketEvents == null)
		{
			state.Economy.MarketEvents = new List<MarketEventEntry>();
			flag = true;
		}
		if (state.Social == null)
		{
			state.Social = new SocialState();
			flag = true;
		}
		if (state.Social.Interests == null)
		{
			state.Social.Interests = new Dictionary<string, InterestState>();
			flag = true;
		}
		if (state.Social.NpcReputation == null)
		{
			state.Social.NpcReputation = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Social.NpcRelationships == null)
		{
			state.Social.NpcRelationships = new Dictionary<string, RelationshipState>();
			flag = true;
		}
		if (state.Social.PairEmotions == null)
		{
			state.Social.PairEmotions = new Dictionary<string, NpcPairEmotionEntry>(StringComparer.OrdinalIgnoreCase);
			flag = true;
		}
		string[] array = state.Social.PairEmotions.Keys.ToArray();
		foreach (string key in array)
		{
			NpcPairEmotionEntry npcPairEmotionEntry = state.Social.PairEmotions[key];
			if (npcPairEmotionEntry == null)
			{
				state.Social.PairEmotions.Remove(key);
				flag = true;
				continue;
			}
			if (npcPairEmotionEntry.EmotionAxes == null)
			{
				npcPairEmotionEntry.EmotionAxes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
				flag = true;
			}
			if (npcPairEmotionEntry.ActiveFlags == null)
			{
				npcPairEmotionEntry.ActiveFlags = new List<string>();
				flag = true;
			}
		}
		if (state.Social.TownSentiment == null)
		{
			state.Social.TownSentiment = new TownSentimentState();
			flag = true;
		}
		if (state.Quests == null)
		{
			state.Quests = new QuestState();
			flag = true;
		}
		if (state.Quests.Available == null)
		{
			state.Quests.Available = new List<QuestEntry>();
			flag = true;
		}
		if (state.Quests.Active == null)
		{
			state.Quests.Active = new List<QuestEntry>();
			flag = true;
		}
		if (state.Quests.Completed == null)
		{
			state.Quests.Completed = new List<QuestEntry>();
			flag = true;
		}
		if (state.Quests.Failed == null)
		{
			state.Quests.Failed = new List<QuestEntry>();
			flag = true;
		}
		if (state.Facts == null)
		{
			state.Facts = new FactTableState();
			flag = true;
		}
		if (state.Facts.Facts == null)
		{
			state.Facts.Facts = new Dictionary<string, FactValue>();
			flag = true;
		}
		if (state.Facts.ProcessedIntents == null)
		{
			state.Facts.ProcessedIntents = new Dictionary<string, ProcessedIntentValue>();
			flag = true;
		}
		if (state.Newspaper == null)
		{
			state.Newspaper = new NewspaperState();
			flag = true;
		}
		if (state.Newspaper.Issues == null)
		{
			state.Newspaper.Issues = new List<NewspaperIssue>();
			flag = true;
		}
		if (state.Newspaper.Articles == null)
		{
			state.Newspaper.Articles = new List<NewspaperArticle>();
			flag = true;
		}
		foreach (NewspaperIssue issue in state.Newspaper.Issues)
		{
			if (issue.Sections == null)
			{
				issue.Sections = new List<string>();
				flag = true;
			}
			if (issue.PredictiveHints == null)
			{
				issue.PredictiveHints = new List<string>();
				flag = true;
			}
			if (issue.MarketSections == null)
			{
				issue.MarketSections = new List<NewspaperMarketLine>();
				flag = true;
			}
			if (issue.MarketHintFallbacks == null)
			{
				issue.MarketHintFallbacks = new List<NewspaperMarketLine>();
				flag = true;
			}
			if (issue.Articles == null)
			{
				issue.Articles = new List<NewspaperArticle>();
				flag = true;
			}
		}
		if (state.Telemetry == null)
		{
			state.Telemetry = new TelemetryState();
			flag = true;
		}
		if (state.Telemetry.Daily == null)
		{
			state.Telemetry.Daily = new DailyTelemetry();
			flag = true;
		}
		if (state.Telemetry.Daily.NpcCommandAppliedByType == null)
		{
			state.Telemetry.Daily.NpcCommandAppliedByType = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.NpcPolicyRejectByReason == null)
		{
			state.Telemetry.Daily.NpcPolicyRejectByReason = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.AmbientCommandAppliedByType == null)
		{
			state.Telemetry.Daily.AmbientCommandAppliedByType = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.AmbientCommandRejectedByType == null)
		{
			state.Telemetry.Daily.AmbientCommandRejectedByType = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.AmbientCommandDuplicateByType == null)
		{
			state.Telemetry.Daily.AmbientCommandDuplicateByType = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.RomanceAxisUpdatesByType == null)
		{
			state.Telemetry.Daily.RomanceAxisUpdatesByType = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.RomanceRejectByReason == null)
		{
			state.Telemetry.Daily.RomanceRejectByReason = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.VisitDenialByReason == null)
		{
			state.Telemetry.Daily.VisitDenialByReason = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.PairEmotionUpdatesByAxis == null)
		{
			state.Telemetry.Daily.PairEmotionUpdatesByAxis = new Dictionary<string, int>();
			flag = true;
		}
		if (state.Telemetry.Daily.AutonomyRejectByReason == null)
		{
			state.Telemetry.Daily.AutonomyRejectByReason = new Dictionary<string, int>();
			flag = true;
		}
		if (state.NpcMemory == null)
		{
			state.NpcMemory = new NpcMemoryState();
			flag = true;
		}
		Dictionary<string, NpcMemoryProfile> profiles = NormalizeNpcMemoryProfiles(state.NpcMemory.Profiles, out var changed, out var mergedCaseVariantEntries);
		if (changed)
		{
			state.NpcMemory.Profiles = profiles;
			flag = true;
		}
		if (mergedCaseVariantEntries > 0)
		{
			monitor.Log($"Merged {mergedCaseVariantEntries} case-variant NPC memory profile entries during save load normalization.", (LogLevel)2);
		}
		foreach (NpcMemoryProfile value3 in state.NpcMemory.Profiles.Values)
		{
			if (value3 == null)
			{
				continue;
			}
			if (value3.Facts == null)
			{
				value3.Facts = new List<NpcMemoryFact>();
				flag = true;
			}
			if (value3.RecentTurns == null)
			{
				value3.RecentTurns = new List<NpcMemoryTurn>();
				flag = true;
			}
			if (value3.ImportantMemories == null)
			{
				value3.ImportantMemories = new List<ImportantMemoryEntry>();
				flag = true;
			}
			if (value3.TopicCounters == null)
			{
				value3.TopicCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
				flag = true;
			}
			foreach (ImportantMemoryEntry importantMemory in value3.ImportantMemories)
			{
				if (importantMemory != null)
				{
					if (importantMemory.Keywords == null)
					{
						importantMemory.Keywords = Array.Empty<string>();
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(importantMemory.Visibility))
					{
						importantMemory.Visibility = "npc_only";
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(importantMemory.Status))
					{
						importantMemory.Status = "active";
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(importantMemory.SourceRefKind))
					{
						importantMemory.SourceRefKind = "chat_rule";
						flag = true;
					}
				}
			}
		}
		if (state.TranscriptArchive == null)
		{
			state.TranscriptArchive = new TranscriptArchiveState();
			flag = true;
		}
		Dictionary<string, NpcTranscriptArchive> archives = NormalizeTranscriptArchives(state.TranscriptArchive.Archives, out var changed2, out var mergedCaseVariantEntries2);
		if (changed2)
		{
			state.TranscriptArchive.Archives = archives;
			flag = true;
		}
		if (mergedCaseVariantEntries2 > 0)
		{
			monitor.Log($"Merged {mergedCaseVariantEntries2} case-variant transcript archive entries during save load normalization.", (LogLevel)2);
		}
		foreach (NpcTranscriptArchive value4 in state.TranscriptArchive.Archives.Values)
		{
			if (value4 == null)
			{
				continue;
			}
			if (value4.RawExchanges == null)
			{
				value4.RawExchanges = new List<TranscriptExchange>();
				flag = true;
			}
			if (value4.Chunks == null)
			{
				value4.Chunks = new List<TranscriptChunkHeader>();
				flag = true;
			}
			if (value4.PendingExchanges == null)
			{
				value4.PendingExchanges = new List<PendingTranscriptExchange>();
				flag = true;
			}
			foreach (TranscriptExchange rawExchange in value4.RawExchanges)
			{
				if (rawExchange != null)
				{
					if (rawExchange.Keywords == null)
					{
						rawExchange.Keywords = Array.Empty<string>();
						flag = true;
					}
					if (rawExchange.LinkedImportantMemoryIds == null)
					{
						rawExchange.LinkedImportantMemoryIds = new List<string>();
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(rawExchange.Visibility))
					{
						rawExchange.Visibility = "npc_only";
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(rawExchange.CompletionState))
					{
						rawExchange.CompletionState = "complete";
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(rawExchange.SourceRefKind))
					{
						rawExchange.SourceRefKind = "chat";
						flag = true;
					}
				}
			}
			foreach (TranscriptChunkHeader chunk in value4.Chunks)
			{
				if (chunk != null)
				{
					if (chunk.TopKeywords == null)
					{
						chunk.TopKeywords = Array.Empty<string>();
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(chunk.CompressionCodec))
					{
						chunk.CompressionCodec = "gzip";
						flag = true;
					}
				}
			}
			foreach (PendingTranscriptExchange pendingExchange in value4.PendingExchanges)
			{
				if (pendingExchange != null)
				{
					if (string.IsNullOrWhiteSpace(pendingExchange.Visibility))
					{
						pendingExchange.Visibility = "npc_only";
						flag = true;
					}
					if (string.IsNullOrWhiteSpace(pendingExchange.SourceRefKind))
					{
						pendingExchange.SourceRefKind = "chat";
						flag = true;
					}
				}
			}
		}
		if (state.TownMemory == null)
		{
			state.TownMemory = new TownMemoryState();
			flag = true;
		}
		if (state.TownMemory.Events == null)
		{
			state.TownMemory.Events = new List<TownMemoryEvent>();
			flag = true;
		}
		Dictionary<string, NpcTownKnowledge> knowledgeByNpc = NormalizeTownKnowledgeByNpc(state.TownMemory.KnowledgeByNpc, out var changed3, out var mergedCaseVariantEntries3);
		if (changed3)
		{
			state.TownMemory.KnowledgeByNpc = knowledgeByNpc;
			flag = true;
		}
		if (mergedCaseVariantEntries3 > 0)
		{
			monitor.Log($"Merged {mergedCaseVariantEntries3} case-variant town memory knowledge entries during save load normalization.", (LogLevel)2);
		}
		foreach (TownMemoryEvent @event in state.TownMemory.Events)
		{
			if (@event != null && @event.Tags == null)
			{
				@event.Tags = Array.Empty<string>();
				flag = true;
			}
		}
		foreach (NpcTownKnowledge value5 in state.TownMemory.KnowledgeByNpc.Values)
		{
			if (value5 != null && value5.ByEventId == null)
			{
				value5.ByEventId = new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase);
				flag = true;
			}
		}
		if (state.Romance == null)
		{
			state.Romance = new RomanceState();
			flag = true;
		}
		if (state.Romance.Profiles == null)
		{
			state.Romance.Profiles = new Dictionary<string, LoveLanguageProfile>(StringComparer.OrdinalIgnoreCase);
			flag = true;
		}
		if (state.Romance.ActiveMicroDates == null)
		{
			state.Romance.ActiveMicroDates = new Dictionary<string, MicroDateState>(StringComparer.OrdinalIgnoreCase);
			flag = true;
		}
		foreach (LoveLanguageProfile value6 in state.Romance.Profiles.Values)
		{
			if (value6 != null)
			{
				if (value6.Axes == null)
				{
					value6.Axes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
					flag = true;
				}
				if (value6.RecentSignals == null)
				{
					value6.RecentSignals = new List<RomanceSignalEntry>();
					flag = true;
				}
				if (string.IsNullOrWhiteSpace(value6.NextBeat))
				{
					value6.NextBeat = "warmth";
					flag = true;
				}
			}
		}
		string[] array2 = state.Romance.ActiveMicroDates.Keys.ToArray();
		foreach (string key2 in array2)
		{
			MicroDateState microDateState = state.Romance.ActiveMicroDates[key2];
			if (microDateState == null)
			{
				state.Romance.ActiveMicroDates.Remove(key2);
				flag = true;
				continue;
			}
			if (string.IsNullOrWhiteSpace(microDateState.Status))
			{
				microDateState.Status = "active";
				flag = true;
			}
			if (microDateState.ExpiresDay < microDateState.IssuedDay)
			{
				microDateState.ExpiresDay = microDateState.IssuedDay;
				flag = true;
			}
		}
		if (state.PlayerFamily == null)
		{
			state.PlayerFamily = new PlayerFamilyState();
			flag = true;
		}
		if (state.PlayerFamily.Children == null)
		{
			state.PlayerFamily.Children = new List<PlayerChildProfile>();
			flag = true;
		}
		for (int num = state.PlayerFamily.Children.Count - 1; num >= 0; num--)
		{
			PlayerChildProfile playerChildProfile = state.PlayerFamily.Children[num];
			if (playerChildProfile == null || string.IsNullOrWhiteSpace(playerChildProfile.Name))
			{
				state.PlayerFamily.Children.RemoveAt(num);
				flag = true;
			}
			else
			{
				playerChildProfile.Name = playerChildProfile.Name.Trim();
				if (string.IsNullOrWhiteSpace(playerChildProfile.AgeStage))
				{
					playerChildProfile.AgeStage = "newborn";
					flag = true;
				}
				else
				{
					string text = playerChildProfile.AgeStage.Trim().ToLowerInvariant();
					bool flag2;
					switch (text)
					{
					case "newborn":
					case "baby":
					case "crawler":
					case "toddler":
					case "child":
					case "infant":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					if (!flag2)
					{
						playerChildProfile.AgeStage = "child";
						flag = true;
					}
					else if (!string.Equals(playerChildProfile.AgeStage, text, StringComparison.Ordinal))
					{
						playerChildProfile.AgeStage = text;
						flag = true;
					}
				}
				if (playerChildProfile.FirstObservedDay <= 0)
				{
					playerChildProfile.FirstObservedDay = Math.Max(1, state.Calendar.Day);
					flag = true;
				}
			}
		}
		bool flag3 = !string.IsNullOrWhiteSpace(state.PlayerFamily.SpouseNpcId) || !string.IsNullOrWhiteSpace(state.PlayerFamily.SpouseName);
		if (state.PlayerFamily.IsMarried != flag3)
		{
			state.PlayerFamily.IsMarried = flag3;
			flag = true;
		}
		bool flag4 = state.PlayerFamily.Children.Count > 0;
		if (state.PlayerFamily.IsParent != flag4)
		{
			state.PlayerFamily.IsParent = flag4;
			flag = true;
		}
		if (state.PlayerFamily.FactVersion < 1)
		{
			state.PlayerFamily.FactVersion = 1;
			flag = true;
		}
		if (state.MiniGames == null)
		{
			state.MiniGames = new MiniGameState();
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician == null)
		{
			state.MiniGames.TownSquareMagician = new TownSquareMagicianState();
			flag = true;
		}
		if (string.IsNullOrWhiteSpace(state.MiniGames.TownSquareMagician.LastOutcome))
		{
			state.MiniGames.TownSquareMagician.LastOutcome = "fresh";
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.AttemptsUsed < 0)
		{
			state.MiniGames.TownSquareMagician.AttemptsUsed = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.HintsUsed < 0)
		{
			state.MiniGames.TownSquareMagician.HintsUsed = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.LifetimeLosses < 0)
		{
			state.MiniGames.TownSquareMagician.LifetimeLosses = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.LifetimeHintsUsed < 0)
		{
			state.MiniGames.TownSquareMagician.LifetimeHintsUsed = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.LifetimeBonusRoundsPlayed < 0)
		{
			state.MiniGames.TownSquareMagician.LifetimeBonusRoundsPlayed = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.RareDryRewardDays < 0)
		{
			state.MiniGames.TownSquareMagician.RareDryRewardDays = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.GrandDryRewardDays < 0)
		{
			state.MiniGames.TownSquareMagician.GrandDryRewardDays = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.ConsecutiveWins < 0)
		{
			state.MiniGames.TownSquareMagician.ConsecutiveWins = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.ConsecutiveLosses < 0)
		{
			state.MiniGames.TownSquareMagician.ConsecutiveLosses = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.ArcProgressPoints < 0)
		{
			state.MiniGames.TownSquareMagician.ArcProgressPoints = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.SessionsStartedToday < 0)
		{
			state.MiniGames.TownSquareMagician.SessionsStartedToday = 0;
			flag = true;
		}
		if (state.MiniGames.TownSquareMagician.PlayedRoundIdsToday == null)
		{
			state.MiniGames.TownSquareMagician.PlayedRoundIdsToday = new List<string>();
			flag = true;
		}
		if (string.IsNullOrWhiteSpace(state.MiniGames.TownSquareMagician.ArcStageId))
		{
			state.MiniGames.TownSquareMagician.ArcStageId = "street_smoke";
			flag = true;
		}
		if (string.IsNullOrWhiteSpace(state.MiniGames.TownSquareMagician.LastPlayStyleTag))
		{
			state.MiniGames.TownSquareMagician.LastPlayStyleTag = "steady";
			flag = true;
		}
		if (string.IsNullOrWhiteSpace(state.Config.Mode))
		{
			state.Config.Mode = "cozy_canon";
			flag = true;
		}
		if (state.Farmhand == null)
		{
			state.Farmhand = new FarmhandState();
			flag = true;
		}
		if (state.Farmhand.Workers == null || state.Farmhand.Workers.Comparer != StringComparer.OrdinalIgnoreCase)
		{
			Dictionary<string, FarmhandWorkerState> dictionary = new Dictionary<string, FarmhandWorkerState>(StringComparer.OrdinalIgnoreCase);
			if (state.Farmhand.Workers != null)
			{
				foreach (var (key3, value2) in state.Farmhand.Workers)
				{
					dictionary[key3] = value2;
				}
			}
			state.Farmhand.Workers = dictionary;
			flag = true;
		}
		if (state.Meetups?.Entries == null)
		{
			state.Meetups = new MeetupState();
			flag = true;
		}
		if (IsOlderThan(state.Version, "0.5.0"))
		{
			state.Version = "0.5.0";
			flag = true;
		}
		if (flag)
		{
			monitor.Log($"State compatibility normalization applied (version {value} -> {state.Version}).", (LogLevel)2);
		}
		return state;
	}

	private static bool IsOlderThan(string? currentVersion, string targetVersion)
	{
		if (!Version.TryParse(currentVersion, out Version result))
		{
			return true;
		}
		if (!Version.TryParse(targetVersion, out Version result2))
		{
			return false;
		}
		return result.CompareTo(result2) < 0;
	}

	private static Dictionary<string, NpcMemoryProfile> NormalizeNpcMemoryProfiles(Dictionary<string, NpcMemoryProfile>? source, out bool changed, out int mergedCaseVariantEntries)
	{
		changed = source == null || source.Comparer != StringComparer.OrdinalIgnoreCase;
		mergedCaseVariantEntries = 0;
		if (source == null)
		{
			return new Dictionary<string, NpcMemoryProfile>(StringComparer.OrdinalIgnoreCase);
		}
		Dictionary<string, NpcMemoryProfile> dictionary = new Dictionary<string, NpcMemoryProfile>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text2, npcMemoryProfile2) in source)
		{
			if (string.IsNullOrWhiteSpace(text2) || npcMemoryProfile2 == null)
			{
				changed = true;
				continue;
			}
			NpcMemoryProfile npcMemoryProfile3 = NormalizeNpcMemoryProfile(npcMemoryProfile2, out var changed2);
			changed |= changed2;
			if (dictionary.TryGetValue(text2, out var value))
			{
				MergeNpcMemoryProfile(value, npcMemoryProfile3);
				mergedCaseVariantEntries++;
				changed = true;
			}
			else
			{
				dictionary[text2] = npcMemoryProfile3;
			}
		}
		return changed ? dictionary : source;
	}

	private static NpcMemoryProfile NormalizeNpcMemoryProfile(NpcMemoryProfile profile, out bool changed)
	{
		changed = false;
		NpcMemoryProfile npcMemoryProfile = profile;
		if (npcMemoryProfile.Facts == null)
		{
			List<NpcMemoryFact> list = (npcMemoryProfile.Facts = new List<NpcMemoryFact>());
		}
		npcMemoryProfile = profile;
		if (npcMemoryProfile.RecentTurns == null)
		{
			List<NpcMemoryTurn> list3 = (npcMemoryProfile.RecentTurns = new List<NpcMemoryTurn>());
		}
		npcMemoryProfile = profile;
		if (npcMemoryProfile.ImportantMemories == null)
		{
			List<ImportantMemoryEntry> list5 = (npcMemoryProfile.ImportantMemories = new List<ImportantMemoryEntry>());
		}
		if (profile.TopicCounters == null)
		{
			profile.TopicCounters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			changed = true;
		}
		else
		{
			Dictionary<string, int> topicCounters = NormalizeSummedIntDictionary(profile.TopicCounters, out var changed2);
			if (changed2)
			{
				profile.TopicCounters = topicCounters;
				changed = true;
			}
		}
		return profile;
	}

	private static void MergeNpcMemoryProfile(NpcMemoryProfile target, NpcMemoryProfile incoming)
	{
		target.Facts = MergeFacts(target.Facts, incoming.Facts);
		target.ImportantMemories = MergeImportantMemories(target.ImportantMemories, incoming.ImportantMemories);
		target.RecentTurns = MergeRecentTurns(target.RecentTurns, incoming.RecentTurns);
		target.TopicCounters = MergeSummedIntDictionaries(target.TopicCounters, incoming.TopicCounters);
		target.LastUpdatedDay = Math.Max(target.LastUpdatedDay, incoming.LastUpdatedDay);
	}

	private static List<NpcMemoryFact> MergeFacts(IEnumerable<NpcMemoryFact>? existing, IEnumerable<NpcMemoryFact>? incoming)
	{
		List<NpcMemoryFact> merged = new List<NpcMemoryFact>();
		Dictionary<string, NpcMemoryFact> byKey = new Dictionary<string, NpcMemoryFact>(StringComparer.OrdinalIgnoreCase);
		foreach (NpcMemoryFact item in existing ?? Enumerable.Empty<NpcMemoryFact>())
		{
			AddFact(item);
		}
		foreach (NpcMemoryFact item2 in incoming ?? Enumerable.Empty<NpcMemoryFact>())
		{
			AddFact(item2);
		}
		return merged;
		void AddFact(NpcMemoryFact? fact)
		{
			if (fact != null && !string.IsNullOrWhiteSpace(fact.Text))
			{
				string key = BuildFactMergeKey(fact);
				if (byKey.TryGetValue(key, out NpcMemoryFact value))
				{
					value.FactId = PreferNonEmpty(value.FactId, fact.FactId);
					value.Category = PreferNonEmpty(value.Category, fact.Category, "event");
					value.Text = PreferNonEmpty(value.Text, fact.Text);
					value.Day = MergeEarliestPositiveDay(value.Day, fact.Day);
					value.Weight = Math.Max(value.Weight, fact.Weight);
					value.LastReferencedDay = Math.Max(value.LastReferencedDay, fact.LastReferencedDay);
				}
				else
				{
					byKey[key] = fact;
					merged.Add(fact);
				}
			}
		}
	}

	private static List<ImportantMemoryEntry> MergeImportantMemories(IEnumerable<ImportantMemoryEntry>? existing, IEnumerable<ImportantMemoryEntry>? incoming)
	{
		List<ImportantMemoryEntry> merged = new List<ImportantMemoryEntry>();
		Dictionary<string, ImportantMemoryEntry> byKey = new Dictionary<string, ImportantMemoryEntry>(StringComparer.OrdinalIgnoreCase);
		foreach (ImportantMemoryEntry item in existing ?? Enumerable.Empty<ImportantMemoryEntry>())
		{
			AddMemory(item);
		}
		foreach (ImportantMemoryEntry item2 in incoming ?? Enumerable.Empty<ImportantMemoryEntry>())
		{
			AddMemory(item2);
		}
		return merged;
		void AddMemory(ImportantMemoryEntry? memory)
		{
			if (memory != null && !string.IsNullOrWhiteSpace(memory.Summary))
			{
				if (memory.Keywords == null)
				{
					string[] array = (memory.Keywords = Array.Empty<string>());
				}
				string key = BuildImportantMemoryMergeKey(memory);
				if (byKey.TryGetValue(key, out ImportantMemoryEntry value))
				{
					value.MemoryId = PreferNonEmpty(value.MemoryId, memory.MemoryId);
					value.Category = PreferNonEmpty(value.Category, memory.Category, "event");
					value.Summary = PreferNonEmpty(value.Summary, memory.Summary);
					value.Importance = Math.Max(value.Importance, memory.Importance);
					value.Visibility = PreferNonEmpty(value.Visibility, memory.Visibility, "npc_only");
					value.Status = PreferNonEmpty(value.Status, memory.Status, "active");
					value.SourceRefKind = PreferNonEmpty(value.SourceRefKind, memory.SourceRefKind, "chat_rule");
					value.SourceRefId = PreferNonEmpty(value.SourceRefId, memory.SourceRefId);
					value.SourceExchangeId = PreferNonEmpty(value.SourceExchangeId, memory.SourceExchangeId);
					value.EvidenceSnippet = PreferNonEmpty(value.EvidenceSnippet, memory.EvidenceSnippet);
					value.CreatedDay = MergeEarliestPositiveDay(value.CreatedDay, memory.CreatedDay);
					value.LastUpdatedDay = Math.Max(value.LastUpdatedDay, memory.LastUpdatedDay);
					value.LastReferencedDay = Math.Max(value.LastReferencedDay, memory.LastReferencedDay);
					value.Keywords = (from keyword in value.Keywords.Concat(memory.Keywords)
						where !string.IsNullOrWhiteSpace(keyword)
						select keyword).Distinct(StringComparer.OrdinalIgnoreCase).Take(18).ToArray();
				}
				else
				{
					byKey[key] = memory;
					merged.Add(memory);
				}
			}
		}
	}

	private static List<NpcMemoryTurn> MergeRecentTurns(IEnumerable<NpcMemoryTurn>? existing, IEnumerable<NpcMemoryTurn>? incoming)
	{
		List<NpcMemoryTurn> merged = new List<NpcMemoryTurn>();
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (NpcMemoryTurn item2 in existing ?? Enumerable.Empty<NpcMemoryTurn>())
		{
			AddTurn(item2);
		}
		foreach (NpcMemoryTurn item3 in incoming ?? Enumerable.Empty<NpcMemoryTurn>())
		{
			AddTurn(item3);
		}
		return merged.OrderBy((NpcMemoryTurn turn) => turn.Day).ToList();
		void AddTurn(NpcMemoryTurn? turn)
		{
			if (turn != null)
			{
				if (turn.Tags == null)
				{
					string[] array = (turn.Tags = Array.Empty<string>());
				}
				string item = $"{turn.Day}|{turn.PlayerText?.Trim()}|{turn.NpcText?.Trim()}";
				if (seen.Add(item))
				{
					merged.Add(turn);
				}
			}
		}
	}

	private static string BuildFactMergeKey(NpcMemoryFact fact)
	{
		if (!string.IsNullOrWhiteSpace(fact.FactId))
		{
			return "factid:" + fact.FactId.Trim();
		}
		return "text:" + fact.Text.Trim();
	}

	private static string BuildImportantMemoryMergeKey(ImportantMemoryEntry memory)
	{
		if (!string.IsNullOrWhiteSpace(memory.MemoryId))
		{
			return "memory:" + memory.MemoryId.Trim();
		}
		if (!string.IsNullOrWhiteSpace(memory.SourceRefId))
		{
			return "source:" + memory.SourceRefKind.Trim() + "|" + memory.SourceRefId.Trim();
		}
		return "summary:" + memory.Category.Trim() + "|" + memory.Summary.Trim();
	}

	private static Dictionary<string, NpcTranscriptArchive> NormalizeTranscriptArchives(Dictionary<string, NpcTranscriptArchive>? source, out bool changed, out int mergedCaseVariantEntries)
	{
		changed = source == null || source.Comparer != StringComparer.OrdinalIgnoreCase;
		mergedCaseVariantEntries = 0;
		if (source == null)
		{
			return new Dictionary<string, NpcTranscriptArchive>(StringComparer.OrdinalIgnoreCase);
		}
		Dictionary<string, NpcTranscriptArchive> dictionary = new Dictionary<string, NpcTranscriptArchive>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text2, npcTranscriptArchive2) in source)
		{
			if (string.IsNullOrWhiteSpace(text2) || npcTranscriptArchive2 == null)
			{
				changed = true;
				continue;
			}
			NpcTranscriptArchive npcTranscriptArchive3 = NormalizeTranscriptArchive(npcTranscriptArchive2, out var changed2);
			changed |= changed2;
			if (dictionary.TryGetValue(text2, out var value))
			{
				MergeTranscriptArchive(value, npcTranscriptArchive3);
				mergedCaseVariantEntries++;
				changed = true;
			}
			else
			{
				dictionary[text2] = npcTranscriptArchive3;
			}
		}
		return changed ? dictionary : source;
	}

	private static NpcTranscriptArchive NormalizeTranscriptArchive(NpcTranscriptArchive archive, out bool changed)
	{
		changed = false;
		NpcTranscriptArchive npcTranscriptArchive = archive;
		if (npcTranscriptArchive.RawExchanges == null)
		{
			List<TranscriptExchange> list = (npcTranscriptArchive.RawExchanges = new List<TranscriptExchange>());
		}
		npcTranscriptArchive = archive;
		if (npcTranscriptArchive.Chunks == null)
		{
			List<TranscriptChunkHeader> list3 = (npcTranscriptArchive.Chunks = new List<TranscriptChunkHeader>());
		}
		npcTranscriptArchive = archive;
		if (npcTranscriptArchive.PendingExchanges == null)
		{
			List<PendingTranscriptExchange> list5 = (npcTranscriptArchive.PendingExchanges = new List<PendingTranscriptExchange>());
		}
		foreach (TranscriptExchange rawExchange in archive.RawExchanges)
		{
			if (rawExchange != null)
			{
				if (rawExchange.Keywords == null)
				{
					rawExchange.Keywords = Array.Empty<string>();
					changed = true;
				}
				if (rawExchange.LinkedImportantMemoryIds == null)
				{
					rawExchange.LinkedImportantMemoryIds = new List<string>();
					changed = true;
				}
			}
		}
		foreach (TranscriptChunkHeader chunk in archive.Chunks)
		{
			if (chunk != null && chunk.TopKeywords == null)
			{
				chunk.TopKeywords = Array.Empty<string>();
				changed = true;
			}
		}
		return archive;
	}

	private static void MergeTranscriptArchive(NpcTranscriptArchive target, NpcTranscriptArchive incoming)
	{
		target.RawExchanges = MergeTranscriptExchanges(target.RawExchanges, incoming.RawExchanges);
		target.PendingExchanges = MergePendingTranscriptExchanges(target.PendingExchanges, incoming.PendingExchanges);
		target.Chunks = MergeTranscriptChunks(target.Chunks, incoming.Chunks);
		target.LastUpdatedDay = Math.Max(target.LastUpdatedDay, incoming.LastUpdatedDay);
	}

	private static List<TranscriptExchange> MergeTranscriptExchanges(IEnumerable<TranscriptExchange>? existing, IEnumerable<TranscriptExchange>? incoming)
	{
		List<TranscriptExchange> merged = new List<TranscriptExchange>();
		Dictionary<string, TranscriptExchange> byKey = new Dictionary<string, TranscriptExchange>(StringComparer.OrdinalIgnoreCase);
		foreach (TranscriptExchange item in existing ?? Enumerable.Empty<TranscriptExchange>())
		{
			AddExchange(item);
		}
		foreach (TranscriptExchange item2 in incoming ?? Enumerable.Empty<TranscriptExchange>())
		{
			AddExchange(item2);
		}
		return (from exchange in merged
			orderby exchange.Day, exchange.TimeOfDay
			select exchange).ToList();
		void AddExchange(TranscriptExchange? exchange)
		{
			if (exchange != null)
			{
				TranscriptExchange transcriptExchange = exchange;
				if (transcriptExchange.Keywords == null)
				{
					string[] array = (transcriptExchange.Keywords = Array.Empty<string>());
				}
				transcriptExchange = exchange;
				if (transcriptExchange.LinkedImportantMemoryIds == null)
				{
					List<string> list = (transcriptExchange.LinkedImportantMemoryIds = new List<string>());
				}
				string key = BuildTranscriptExchangeMergeKey(exchange);
				if (byKey.TryGetValue(key, out TranscriptExchange value))
				{
					value.RequestToken = PreferNonEmpty(value.RequestToken, exchange.RequestToken);
					value.NpcId = PreferNonEmpty(value.NpcId, exchange.NpcId);
					value.NpcDisplayName = PreferNonEmpty(value.NpcDisplayName, exchange.NpcDisplayName);
					value.Day = Math.Max(value.Day, exchange.Day);
					value.TimeOfDay = Math.Max(value.TimeOfDay, exchange.TimeOfDay);
					value.Season = PreferNonEmpty(value.Season, exchange.Season, "spring");
					value.Year = Math.Max(value.Year, exchange.Year);
					value.LocationName = PreferNonEmpty(value.LocationName, exchange.LocationName);
					value.ContextTag = PreferNonEmpty(value.ContextTag, exchange.ContextTag, "player_chat");
					value.PlayerText = PreferNonEmpty(value.PlayerText, exchange.PlayerText);
					value.NpcText = PreferNonEmpty(value.NpcText, exchange.NpcText);
					value.Keywords = (from keyword in value.Keywords.Concat(exchange.Keywords)
						where !string.IsNullOrWhiteSpace(keyword)
						select keyword).Distinct(StringComparer.OrdinalIgnoreCase).Take(24).ToArray();
					value.Importance = Math.Max(value.Importance, exchange.Importance);
					value.Visibility = PreferNonEmpty(value.Visibility, exchange.Visibility, "npc_only");
					value.CompletionState = PreferNonEmpty(value.CompletionState, exchange.CompletionState, "complete");
					value.SourceRefKind = PreferNonEmpty(value.SourceRefKind, exchange.SourceRefKind, "chat");
					value.SourceRefId = PreferNonEmpty(value.SourceRefId, exchange.SourceRefId);
					value.LinkedImportantMemoryIds = (from id in value.LinkedImportantMemoryIds.Concat(exchange.LinkedImportantMemoryIds)
						where !string.IsNullOrWhiteSpace(id)
						select id).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
				}
				else
				{
					byKey[key] = exchange;
					merged.Add(exchange);
				}
			}
		}
	}

	private static List<PendingTranscriptExchange> MergePendingTranscriptExchanges(IEnumerable<PendingTranscriptExchange>? existing, IEnumerable<PendingTranscriptExchange>? incoming)
	{
		List<PendingTranscriptExchange> merged = new List<PendingTranscriptExchange>();
		Dictionary<string, PendingTranscriptExchange> byKey = new Dictionary<string, PendingTranscriptExchange>(StringComparer.OrdinalIgnoreCase);
		foreach (PendingTranscriptExchange item in existing ?? Enumerable.Empty<PendingTranscriptExchange>())
		{
			AddPending(item);
		}
		foreach (PendingTranscriptExchange item2 in incoming ?? Enumerable.Empty<PendingTranscriptExchange>())
		{
			AddPending(item2);
		}
		return (from pending in merged
			orderby pending.Day, pending.TimeOfDay
			select pending).ToList();
		void AddPending(PendingTranscriptExchange? pending)
		{
			if (pending != null)
			{
				string key = BuildPendingTranscriptExchangeMergeKey(pending);
				if (byKey.TryGetValue(key, out PendingTranscriptExchange value))
				{
					value.RequestToken = PreferNonEmpty(value.RequestToken, pending.RequestToken);
					value.NpcId = PreferNonEmpty(value.NpcId, pending.NpcId);
					value.NpcDisplayName = PreferNonEmpty(value.NpcDisplayName, pending.NpcDisplayName);
					value.Day = Math.Max(value.Day, pending.Day);
					value.TimeOfDay = Math.Max(value.TimeOfDay, pending.TimeOfDay);
					value.Season = PreferNonEmpty(value.Season, pending.Season, "spring");
					value.Year = Math.Max(value.Year, pending.Year);
					value.LocationName = PreferNonEmpty(value.LocationName, pending.LocationName);
					value.ContextTag = PreferNonEmpty(value.ContextTag, pending.ContextTag, "player_chat");
					value.PlayerText = PreferNonEmpty(value.PlayerText, pending.PlayerText);
					value.Visibility = PreferNonEmpty(value.Visibility, pending.Visibility, "npc_only");
					value.SourceRefKind = PreferNonEmpty(value.SourceRefKind, pending.SourceRefKind, "chat");
					value.SourceRefId = PreferNonEmpty(value.SourceRefId, pending.SourceRefId);
				}
				else
				{
					byKey[key] = pending;
					merged.Add(pending);
				}
			}
		}
	}

	private static List<TranscriptChunkHeader> MergeTranscriptChunks(IEnumerable<TranscriptChunkHeader>? existing, IEnumerable<TranscriptChunkHeader>? incoming)
	{
		List<TranscriptChunkHeader> merged = new List<TranscriptChunkHeader>();
		Dictionary<string, TranscriptChunkHeader> byKey = new Dictionary<string, TranscriptChunkHeader>(StringComparer.OrdinalIgnoreCase);
		foreach (TranscriptChunkHeader item in existing ?? Enumerable.Empty<TranscriptChunkHeader>())
		{
			AddChunk(item);
		}
		foreach (TranscriptChunkHeader item2 in incoming ?? Enumerable.Empty<TranscriptChunkHeader>())
		{
			AddChunk(item2);
		}
		return (from chunk in merged
			orderby chunk.DayRangeStart, chunk.DayRangeEnd
			select chunk).ToList();
		void AddChunk(TranscriptChunkHeader? chunk)
		{
			if (chunk != null)
			{
				if (chunk.TopKeywords == null)
				{
					string[] array = (chunk.TopKeywords = Array.Empty<string>());
				}
				string key = (string.IsNullOrWhiteSpace(chunk.ChunkId) ? $"summary:{chunk.DayRangeStart}|{chunk.DayRangeEnd}|{chunk.Summary?.Trim()}" : ("chunk:" + chunk.ChunkId.Trim()));
				if (byKey.TryGetValue(key, out TranscriptChunkHeader value))
				{
					value.NpcId = PreferNonEmpty(value.NpcId, chunk.NpcId);
					value.DayRangeStart = MergeEarliestPositiveDay(value.DayRangeStart, chunk.DayRangeStart);
					value.DayRangeEnd = Math.Max(value.DayRangeEnd, chunk.DayRangeEnd);
					value.ExchangeCount = Math.Max(value.ExchangeCount, chunk.ExchangeCount);
					value.Summary = PreferLongerNonEmpty(value.Summary, chunk.Summary);
					value.TopKeywords = (from keyword in value.TopKeywords.Concat(chunk.TopKeywords)
						where !string.IsNullOrWhiteSpace(keyword)
						select keyword).Distinct(StringComparer.OrdinalIgnoreCase).Take(18).ToArray();
					value.ImportanceMax = Math.Max(value.ImportanceMax, chunk.ImportanceMax);
					value.CompressionCodec = PreferNonEmpty(value.CompressionCodec, chunk.CompressionCodec, "gzip");
					value.CompressedPayloadBase64 = PreferLongerNonEmpty(value.CompressedPayloadBase64, chunk.CompressedPayloadBase64);
				}
				else
				{
					byKey[key] = chunk;
					merged.Add(chunk);
				}
			}
		}
	}

	private static string BuildTranscriptExchangeMergeKey(TranscriptExchange exchange)
	{
		if (!string.IsNullOrWhiteSpace(exchange.ExchangeId))
		{
			return "exchange:" + exchange.ExchangeId.Trim();
		}
		if (string.IsNullOrWhiteSpace(exchange.RequestToken))
		{
			return $"text:{exchange.Day}|{exchange.PlayerText?.Trim()}|{exchange.NpcText?.Trim()}";
		}
		return $"request:{exchange.RequestToken.Trim()}|{exchange.Day}|{exchange.PlayerText?.Trim()}|{exchange.NpcText?.Trim()}";
	}

	private static string BuildPendingTranscriptExchangeMergeKey(PendingTranscriptExchange exchange)
	{
		if (!string.IsNullOrWhiteSpace(exchange.ExchangeId))
		{
			return "pending:" + exchange.ExchangeId.Trim();
		}
		if (string.IsNullOrWhiteSpace(exchange.RequestToken))
		{
			return $"pendingtext:{exchange.Day}|{exchange.PlayerText?.Trim()}";
		}
		return $"request:{exchange.RequestToken.Trim()}|{exchange.Day}|{exchange.PlayerText?.Trim()}";
	}

	private static Dictionary<string, NpcTownKnowledge> NormalizeTownKnowledgeByNpc(Dictionary<string, NpcTownKnowledge>? source, out bool changed, out int mergedCaseVariantEntries)
	{
		changed = source == null || source.Comparer != StringComparer.OrdinalIgnoreCase;
		mergedCaseVariantEntries = 0;
		if (source == null)
		{
			return new Dictionary<string, NpcTownKnowledge>(StringComparer.OrdinalIgnoreCase);
		}
		Dictionary<string, NpcTownKnowledge> dictionary = new Dictionary<string, NpcTownKnowledge>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text2, npcTownKnowledge2) in source)
		{
			if (string.IsNullOrWhiteSpace(text2) || npcTownKnowledge2 == null)
			{
				changed = true;
				continue;
			}
			NpcTownKnowledge npcTownKnowledge3 = NormalizeNpcTownKnowledge(npcTownKnowledge2, out var changed2);
			changed |= changed2;
			if (dictionary.TryGetValue(text2, out var value))
			{
				MergeNpcTownKnowledge(value, npcTownKnowledge3);
				mergedCaseVariantEntries++;
				changed = true;
			}
			else
			{
				dictionary[text2] = npcTownKnowledge3;
			}
		}
		return changed ? dictionary : source;
	}

	private static NpcTownKnowledge NormalizeNpcTownKnowledge(NpcTownKnowledge knowledge, out bool changed)
	{
		changed = false;
		if (knowledge.ByEventId == null)
		{
			knowledge.ByEventId = new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase);
			changed = true;
			return knowledge;
		}
		Dictionary<string, TownKnowledgeEntry> dictionary = new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase);
		bool flag = knowledge.ByEventId.Comparer != StringComparer.OrdinalIgnoreCase;
		int num = 0;
		foreach (var (text2, townKnowledgeEntry2) in knowledge.ByEventId)
		{
			TownKnowledgeEntry value;
			if (string.IsNullOrWhiteSpace(text2) || townKnowledgeEntry2 == null)
			{
				flag = true;
			}
			else if (dictionary.TryGetValue(text2, out value))
			{
				MergeTownKnowledgeEntry(value, townKnowledgeEntry2);
				num++;
				flag = true;
			}
			else
			{
				dictionary[text2] = townKnowledgeEntry2;
			}
		}
		if (flag || num > 0)
		{
			knowledge.ByEventId = dictionary;
			changed = true;
		}
		return knowledge;
	}

	private static void MergeNpcTownKnowledge(NpcTownKnowledge target, NpcTownKnowledge incoming)
	{
		if (target.ByEventId == null)
		{
			Dictionary<string, TownKnowledgeEntry> dictionary = (target.ByEventId = new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase));
		}
		foreach (var (text2, townKnowledgeEntry2) in incoming.ByEventId ?? new Dictionary<string, TownKnowledgeEntry>(StringComparer.OrdinalIgnoreCase))
		{
			if (!string.IsNullOrWhiteSpace(text2) && townKnowledgeEntry2 != null)
			{
				if (target.ByEventId.TryGetValue(text2, out TownKnowledgeEntry value))
				{
					MergeTownKnowledgeEntry(value, townKnowledgeEntry2);
				}
				else
				{
					target.ByEventId[text2] = townKnowledgeEntry2;
				}
			}
		}
	}

	private static void MergeTownKnowledgeEntry(TownKnowledgeEntry target, TownKnowledgeEntry incoming)
	{
		target.Knows |= incoming.Knows;
		target.LearnedDay = MergeEarliestPositiveDay(target.LearnedDay, incoming.LearnedDay);
		target.MentionCount = Math.Max(target.MentionCount, incoming.MentionCount);
		target.LastMentionDay = Math.Max(target.LastMentionDay, incoming.LastMentionDay);
		target.Angle = PreferNonEmpty(target.Angle, incoming.Angle, "neutral");
		target.LearnedFromNpc = PreferNonEmpty(target.LearnedFromNpc, incoming.LearnedFromNpc);
	}

	private static Dictionary<string, int> NormalizeSummedIntDictionary(Dictionary<string, int> source, out bool changed)
	{
		changed = source.Comparer != StringComparer.OrdinalIgnoreCase;
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text2, num2) in source)
		{
			int value;
			if (string.IsNullOrWhiteSpace(text2))
			{
				changed = true;
			}
			else if (dictionary.TryGetValue(text2, out value))
			{
				dictionary[text2] = value + num2;
				changed = true;
			}
			else
			{
				dictionary[text2] = num2;
			}
		}
		return changed ? dictionary : source;
	}

	private static Dictionary<string, int> MergeSummedIntDictionaries(Dictionary<string, int>? existing, Dictionary<string, int>? incoming)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int>[] array = new Dictionary<string, int>[2] { existing, incoming };
		foreach (Dictionary<string, int> dictionary2 in array)
		{
			if (dictionary2 == null)
			{
				continue;
			}
			foreach (var (text2, num2) in dictionary2)
			{
				if (!string.IsNullOrWhiteSpace(text2))
				{
					dictionary.TryGetValue(text2, out var value);
					dictionary[text2] = value + num2;
				}
			}
		}
		return dictionary;
	}

	private static int MergeEarliestPositiveDay(int existing, int incoming)
	{
		if (existing <= 0)
		{
			return incoming;
		}
		if (incoming <= 0)
		{
			return existing;
		}
		return Math.Min(existing, incoming);
	}

	private static string PreferNonEmpty(string? existing, string? incoming, string fallback = "")
	{
		if (!string.IsNullOrWhiteSpace(existing))
		{
			return existing.Trim();
		}
		if (!string.IsNullOrWhiteSpace(incoming))
		{
			return incoming.Trim();
		}
		return fallback;
	}

	private static string PreferLongerNonEmpty(string? existing, string? incoming)
	{
		string text = existing?.Trim() ?? string.Empty;
		string text2 = incoming?.Trim() ?? string.Empty;
		if (text.Length == 0)
		{
			return text2;
		}
		if (text2.Length == 0)
		{
			return text;
		}
		return (text2.Length > text.Length) ? text2 : text;
	}
}
