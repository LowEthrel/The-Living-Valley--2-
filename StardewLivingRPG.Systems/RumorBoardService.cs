using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class RumorBoardService
{
	private const int MaxAvailableBoardQuests = 4;

	private const int MaxActiveBoardQuests = 4;

	private static readonly HashSet<string> ValidResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"stone", "copper_ore", "iron_ore", "gold_ore", "iridium_ore", "coal", "quartz", "refined_quartz", "earth_crystal", "frozen_tear",
		"fire_quartz", "amethyst", "topaz", "jade", "aquamarine", "ruby", "emerald", "diamond"
	};

	private static readonly HashSet<string> ValidNpcTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"lewis", "pierre", "robin", "abigail", "alex", "caroline", "clint", "demetrius", "dwarf", "elliott",
		"emily", "evelyn", "george", "gil", "gunther", "gus", "haley", "harvey", "jas", "jodi",
		"kent", "krobus", "leah", "leo", "linus", "marnie", "marlon", "maru", "morris", "pam",
		"penny", "qi", "sam", "sandy", "sebastian", "shane", "vincent", "willy", "wizard"
	};

	private static readonly HashSet<string> SupplementalSupplyItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"wild_horseradish", "daffodil", "leek", "dandelion", "salmonberry", "blackberry", "spice_berry", "sweet_pea", "grape", "hazelnut",
		"common_mushroom", "chanterelle", "morel", "red_mushroom", "purple_mushroom", "winter_root", "crystal_fruit", "snow_yam", "crocus", "holly",
		"anchovy", "sardine", "herring", "tuna", "salmon", "sunfish", "catfish", "shad", "smallmouth_bass", "largemouth_bass",
		"carp", "bream", "pike", "red_mullet", "tilapia", "squid", "halibut", "walleye", "eel", "flounder",
		"chub", "sturgeon", "ghostfish", "wood", "hardwood", "fiber", "sap", "clay"
	};

	private static readonly Dictionary<string, string> SupplyAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["parsnips"] = "parsnip",
		["potatoes"] = "potato",
		["cauliflowers"] = "cauliflower",
		["blueberries"] = "blueberry",
		["melons"] = "melon",
		["pumpkins"] = "pumpkin",
		["cranberries"] = "cranberry",
		["corns"] = "corn",
		["wheats"] = "wheat",
		["tomatoes"] = "tomato",
		["berries"] = "blackberry",
		["spice_berries"] = "spice_berry",
		["sweet_peas"] = "sweet_pea",
		["salmonberries"] = "salmonberry",
		["horseradish"] = "wild_horseradish",
		["wild_horseradishes"] = "wild_horseradish",
		["largemouth_basses"] = "largemouth_bass",
		["smallmouth_basses"] = "smallmouth_bass",
		["goat_milks"] = "goat_milk",
		["large_milks"] = "large_milk",
		["large_goat_milks"] = "large_goat_milk",
		["large_eggs"] = "large_egg",
		["large_brown_eggs"] = "large_brown_egg",
		["woods"] = "wood"
	};

	private static readonly Dictionary<string, int> ResourceUnitValues = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		["stone"] = 2,
		["copper_ore"] = 75,
		["iron_ore"] = 150,
		["gold_ore"] = 250,
		["iridium_ore"] = 100,
		["coal"] = 150,
		["quartz"] = 50,
		["refined_quartz"] = 50,
		["earth_crystal"] = 50,
		["frozen_tear"] = 75,
		["fire_quartz"] = 100,
		["amethyst"] = 100,
		["topaz"] = 80,
		["jade"] = 200,
		["aquamarine"] = 180,
		["ruby"] = 250,
		["emerald"] = 250,
		["diamond"] = 750
	};

	private static readonly Dictionary<string, int> SupplyUnitValues = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		["wild_horseradish"] = 50,
		["daffodil"] = 30,
		["leek"] = 60,
		["dandelion"] = 40,
		["salmonberry"] = 5,
		["blackberry"] = 25,
		["spice_berry"] = 80,
		["sweet_pea"] = 50,
		["grape"] = 80,
		["hazelnut"] = 90,
		["common_mushroom"] = 40,
		["chanterelle"] = 160,
		["morel"] = 150,
		["red_mushroom"] = 75,
		["purple_mushroom"] = 250,
		["winter_root"] = 70,
		["crystal_fruit"] = 150,
		["snow_yam"] = 100,
		["crocus"] = 60,
		["holly"] = 80,
		["anchovy"] = 30,
		["sardine"] = 40,
		["herring"] = 30,
		["tuna"] = 100,
		["salmon"] = 75,
		["sunfish"] = 30,
		["catfish"] = 200,
		["shad"] = 60,
		["smallmouth_bass"] = 50,
		["largemouth_bass"] = 100,
		["carp"] = 30,
		["bream"] = 45,
		["pike"] = 100,
		["red_mullet"] = 75,
		["tilapia"] = 75,
		["squid"] = 80,
		["halibut"] = 80,
		["walleye"] = 105,
		["eel"] = 85,
		["flounder"] = 100,
		["chub"] = 50,
		["sturgeon"] = 200,
		["ghostfish"] = 45,
		["wood"] = 2,
		["hardwood"] = 15,
		["fiber"] = 1,
		["sap"] = 2,
		["clay"] = 20
	};

	public void RefreshDailyRumors(SaveState state)
	{
		state.Quests.Available.Clear();
		string preferredTarget = TrySelectEventDerivedSupplyTarget(state);
		string text = SelectFreshSupplyTarget(state, preferredTarget, $"daily_crop_{state.Calendar.Day}");
		string preferredTarget2 = TrySelectEventDerivedVisitTarget(state);
		string text2 = SelectFreshVisitTarget(state, preferredTarget2, $"daily_social_{state.Calendar.Day}");
		state.Quests.Available.Add(new QuestEntry
		{
			QuestId = $"quest_gather_{text}_{state.Calendar.Day}",
			TemplateId = "gather_crop",
			Status = "available",
			Source = "rumor_mill",
			Issuer = "lewis",
			ExpiresDay = state.Calendar.Day + 3,
			Summary = QuestTextHelper.BuildQuestSummary("lewis", "gather_crop", text, 20),
			TargetItem = text,
			TargetCount = 20,
			RewardGold = 500
		});
		state.Quests.Available.Add(new QuestEntry
		{
			QuestId = $"quest_social_{state.Calendar.Day}",
			TemplateId = "social_visit",
			Status = "available",
			Source = "rumor_mill",
			Issuer = "haley",
			ExpiresDay = state.Calendar.Day + 2,
			Summary = QuestTextHelper.BuildQuestSummary("haley", "social_visit", text2, 1),
			TargetItem = text2,
			TargetCount = 1,
			RewardGold = 250
		});
		TrimAvailableQuestsToBoardCapacity(state);
	}

	public void ExpireOverdueQuests(SaveState state)
	{
		int currentDay = ResolveEffectiveCurrentDay(state);
		if (currentDay > state.Calendar.Day)
		{
			state.Calendar.Day = currentDay;
		}
		List<QuestEntry> list = state.Quests.Available.Where((QuestEntry q) => q.ExpiresDay > 0 && currentDay > q.ExpiresDay).ToList();
		foreach (QuestEntry item in list)
		{
			state.Quests.Available.Remove(item);
		}
		List<QuestEntry> list2 = state.Quests.Active.Where((QuestEntry q) => q.ExpiresDay > 0 && currentDay > q.ExpiresDay).ToList();
		foreach (QuestEntry item2 in list2)
		{
			state.Quests.Active.Remove(item2);
			item2.Status = "failed";
			state.Quests.Failed.Add(item2);
			state.Facts.Facts["quest:" + item2.QuestId + ":failed"] = new FactValue
			{
				Value = true,
				SetDay = currentDay,
				Source = "system"
			};
			state.Social.TownSentiment.Community = Math.Clamp(state.Social.TownSentiment.Community - 1, -100, 100);
			if (!string.IsNullOrWhiteSpace(item2.Issuer))
			{
				state.Social.NpcReputation.TryGetValue(item2.Issuer, out var value);
				state.Social.NpcReputation[item2.Issuer] = Math.Clamp(value - 1, -100, 100);
			}
			state.Telemetry.Daily.WorldMutations++;
		}
		TrimAvailableQuestsToBoardCapacity(state);
	}

	private static int ResolveEffectiveCurrentDay(SaveState state)
	{
		int num = Math.Max(1, state.Calendar.Day);
		int num2 = TryGetWorldAbsoluteDayFromGame();
		if (num2 <= 0)
		{
			return num;
		}
		return Math.Max(num, num2);
	}

	private static int TryGetWorldAbsoluteDayFromGame()
	{
		int dayOfMonth = Game1.dayOfMonth;
		int year = Game1.year;
		string currentSeason = Game1.currentSeason;
		if (year <= 0 || dayOfMonth <= 0 || string.IsNullOrWhiteSpace(currentSeason))
		{
			return 0;
		}
		string text = currentSeason.Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		int num = text switch
		{
			"spring" => 0, 
			"summer" => 1, 
			"fall" => 2, 
			"winter" => 3, 
			_ => 0, 
		};
		if (1 == 0)
		{
		}
		int num2 = num;
		int num3 = Math.Clamp(dayOfMonth, 1, 28);
		return (Math.Max(1, year) - 1) * 112 + num2 * 28 + num3;
	}

	public bool AcceptQuest(SaveState state, string questId)
	{
		ExpireOverdueQuests(state);
		if (state.Quests.Active.Count >= 4)
		{
			return false;
		}
		QuestEntry questEntry = state.Quests.Available.FirstOrDefault((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase));
		if (questEntry == null)
		{
			return false;
		}
		state.Quests.Available.Remove(questEntry);
		questEntry.Status = "active";
		state.Quests.Active.Add(questEntry);
		state.Facts.Facts.Remove(BuildSocialVisitFactKey(questEntry.QuestId));
		state.Facts.Facts["quest:" + questEntry.QuestId + ":accepted"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "system"
		};
		state.Telemetry.Daily.RumorBoardAccepts++;
		return true;
	}

	public int RecordSocialVisitProgress(SaveState state, string npcName)
	{
		string text = NormalizeNpcTarget(npcName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return 0;
		}
		int num = 0;
		foreach (QuestEntry item in state.Quests.Active)
		{
			if (!string.Equals(item.TemplateId, "social_visit", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string a = NormalizeNpcTarget(item.TargetItem);
			if (string.Equals(a, text, StringComparison.OrdinalIgnoreCase))
			{
				string key = BuildSocialVisitFactKey(item.QuestId);
				if (!state.Facts.Facts.TryGetValue(key, out FactValue value) || !value.Value)
				{
					state.Facts.Facts[key] = new FactValue
					{
						Value = true,
						SetDay = state.Calendar.Day,
						Source = "system"
					};
					num++;
				}
			}
		}
		return num;
	}

	public bool CompleteQuest(SaveState state, string questId)
	{
		QuestEntry questEntry = state.Quests.Active.FirstOrDefault((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase));
		if (questEntry == null)
		{
			return false;
		}
		CompleteQuestInternal(state, questEntry);
		return true;
	}

	public QuestCompletionResult CompleteQuestWithChecks(SaveState state, string questId, Farmer? player, bool consumeItems = true)
	{
		QuestProgressResult questProgress = GetQuestProgress(state, questId, player);
		if (!questProgress.Exists)
		{
			return new QuestCompletionResult
			{
				Success = false,
				Message = QuestTextHelper.BuildQuestNotFoundMessage(questId)
			};
		}
		QuestEntry quest = questProgress.Quest;
		if (!questProgress.IsReadyToComplete)
		{
			if (string.Equals(quest.TemplateId, "social_visit", StringComparison.OrdinalIgnoreCase))
			{
				string questTargetDisplayName = QuestTextHelper.GetQuestTargetDisplayName(quest);
				return new QuestCompletionResult
				{
					Success = false,
					Message = QuestTextHelper.BuildVisitFirstMessage(questTargetDisplayName)
				};
			}
			return new QuestCompletionResult
			{
				Success = false,
				Message = QuestTextHelper.BuildNotReadyMessage(QuestTextHelper.BuildQuestTitle(quest))
			};
		}
		if (questProgress.RequiresItems && questProgress.HaveCount < questProgress.NeedCount)
		{
			return new QuestCompletionResult
			{
				Success = false,
				Message = QuestTextHelper.BuildNeedItemsMessage(questProgress.NeedCount, QuestTextHelper.GetQuestTargetDisplayName(quest), questProgress.HaveCount)
			};
		}
		int num = 0;
		if (questProgress.RequiresItems & consumeItems)
		{
			num = questProgress.NeedCount;
			ConsumeMatchingItems(player, quest.TargetItem, questProgress.NeedCount);
		}
		CompleteQuestInternal(state, quest);
		int num2 = Math.Max(0, quest.RewardGold);
		if (player != null && num2 > 0)
		{
			player.Money += num2;
		}
		string title = QuestTextHelper.BuildQuestTitle(quest);
		return new QuestCompletionResult
		{
			Success = true,
			Message = QuestTextHelper.BuildCompletedMessage(title, num2, questProgress.RequiresItems ? num : 0, QuestTextHelper.GetQuestTargetDisplayName(quest)),
			RewardGold = num2
		};
	}

	public QuestProgressResult GetQuestProgress(SaveState state, string questId, Farmer? player)
	{
		QuestEntry questEntry = state.Quests.Active.FirstOrDefault((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase));
		if (questEntry == null)
		{
			return QuestProgressResult.NotFound(questId);
		}
		if (string.Equals(questEntry.TemplateId, "social_visit", StringComparison.OrdinalIgnoreCase))
		{
			string item = NormalizeNpcTarget(questEntry.TargetItem);
			if (!ValidNpcTargets.Contains(item))
			{
				return new QuestProgressResult
				{
					Exists = true,
					QuestId = questEntry.QuestId,
					Quest = questEntry,
					RequiresItems = false,
					NeedCount = 0,
					HaveCount = 0,
					IsReadyToComplete = true
				};
			}
			bool flag = HasRecordedSocialVisit(state, questEntry);
			return new QuestProgressResult
			{
				Exists = true,
				QuestId = questEntry.QuestId,
				Quest = questEntry,
				RequiresItems = false,
				NeedCount = 1,
				HaveCount = (flag ? 1 : 0),
				IsReadyToComplete = flag
			};
		}
		bool flag2 = RequiresItemDelivery(questEntry.TemplateId);
		int num = (flag2 ? Math.Max(1, questEntry.TargetCount) : 0);
		int num2 = (flag2 ? CountMatchingItems(player, questEntry.TargetItem) : 0);
		return new QuestProgressResult
		{
			Exists = true,
			QuestId = questEntry.QuestId,
			Quest = questEntry,
			RequiresItems = flag2,
			NeedCount = num,
			HaveCount = num2,
			IsReadyToComplete = (!flag2 || num2 >= num)
		};
	}

	public QuestProposalResult CreateQuestFromNpcProposal(SaveState state, string npcId, string templateId, string target, string urgency, string intentKey, int? requestedCount = null)
	{
		if (state.Facts.ProcessedIntents.ContainsKey(intentKey))
		{
			return QuestProposalResult.Duplicate;
		}
		string text = NormalizeTemplate(templateId);
		string text2 = NormalizeTargetForTemplate(state, text, target, intentKey);
		string text3 = NormalizeUrgency(urgency);
		int? num = requestedCount ?? TryExtractRequestedCount(target);
		var (num2, minRewardGold, num3) = BoundsForTemplateAndUrgency(text, text3);
		if (num.HasValue)
		{
			num2 = ResolveRequestedCountForTemplate(text, num.Value, num2);
		}
		int rewardGold = ComputeRewardGold(state, text, text2, text3, num2, minRewardGold);
		int value = Math.Abs(intentKey.GetHashCode()) % 100000;
		string questId = $"quest_ai_{text}_{text2}_{state.Calendar.Day}_{value}";
		if (state.Quests.Available.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)) || state.Quests.Active.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)) || state.Quests.Completed.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)))
		{
			return QuestProposalResult.Duplicate;
		}
		QuestEntry item = new QuestEntry
		{
			QuestId = questId,
			TemplateId = text,
			Status = "available",
			Source = "npc_intent",
			Issuer = npcId,
			ExpiresDay = state.Calendar.Day + num3,
			Summary = QuestTextHelper.BuildQuestSummary(npcId, text, text2, num2),
			TargetItem = text2,
			TargetCount = num2,
			RewardGold = rewardGold
		};
		state.Quests.Available.Add(item);
		TrimAvailableQuestsToBoardCapacity(state);
		state.Facts.ProcessedIntents[intentKey] = new ProcessedIntentValue
		{
			Day = state.Calendar.Day,
			NpcId = npcId,
			Command = "propose_quest",
			Status = "applied"
		};
		state.Facts.Facts["quest:" + questId + ":proposed"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return new QuestProposalResult
		{
			CreatedQuestId = questId,
			RequestedTemplate = templateId,
			RequestedTarget = target,
			RequestedUrgency = urgency,
			AppliedTemplate = text,
			AppliedTarget = text2,
			AppliedUrgency = text3,
			Count = num2,
			RewardGold = rewardGold,
			ExpiresDelta = num3
		};
	}

	private static void TrimAvailableQuestsToBoardCapacity(SaveState state)
	{
		while (state.Quests.Available.Count > 4)
		{
			state.Quests.Available.RemoveAt(0);
		}
	}

	private static void CompleteQuestInternal(SaveState state, QuestEntry quest)
	{
		state.Quests.Active.Remove(quest);
		quest.Status = "completed";
		state.Quests.Completed.Add(quest);
		state.Facts.Facts["quest:" + quest.QuestId + ":completed"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "system"
		};
		ApplyRewards(state, quest);
		InterestInfluenceService.ApplyQuestCompletion(state, quest);
		state.Telemetry.Daily.RumorBoardCompletions++;
	}

	private static bool RequiresItemDelivery(string templateId)
	{
		return string.Equals(templateId, "gather_crop", StringComparison.OrdinalIgnoreCase) || string.Equals(templateId, "deliver_item", StringComparison.OrdinalIgnoreCase) || string.Equals(templateId, "mine_resource", StringComparison.OrdinalIgnoreCase);
	}

	private static int CountMatchingItems(Farmer? player, string target)
	{
		if (((player != null) ? player.Items : null) == null)
		{
			return 0;
		}
		int num = 0;
		string normalizedTarget = NormalizeItemKey(target);
		string canonicalTarget = NormalizeSupplyCandidate(target);
		foreach (Item item in player.Items)
		{
			if (item != null && ItemMatchesTarget(item, normalizedTarget, canonicalTarget))
			{
				num += Math.Max(1, item.Stack);
			}
		}
		return num;
	}

	private static void ConsumeMatchingItems(Farmer? player, string target, int needed)
	{
		if (((player != null) ? player.Items : null) == null || needed <= 0)
		{
			return;
		}
		string normalizedTarget = NormalizeItemKey(target);
		string canonicalTarget = NormalizeSupplyCandidate(target);
		for (int i = 0; i < player.Items.Count; i++)
		{
			if (needed <= 0)
			{
				break;
			}
			Item val = player.Items[i];
			if (val != null && ItemMatchesTarget(val, normalizedTarget, canonicalTarget))
			{
				int num = Math.Min(needed, Math.Max(1, val.Stack));
				val.Stack -= num;
				needed -= num;
				if (val.Stack <= 0)
				{
					player.Items[i] = null;
				}
			}
		}
	}

	private static string NormalizeItemKey(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		string input = value.Trim().ToLowerInvariant().Replace("_", " ", StringComparison.Ordinal)
			.Replace("-", " ", StringComparison.Ordinal);
		input = Regex.Replace(input, "[^\\p{L}\\p{Nd}]+", "_", RegexOptions.CultureInvariant);
		input = Regex.Replace(input, "_+", "_", RegexOptions.CultureInvariant);
		return input.Trim('_');
	}

	private static bool ItemMatchesTarget(Item item, string normalizedTarget, string canonicalTarget)
	{
		if (string.IsNullOrWhiteSpace(normalizedTarget))
		{
			return false;
		}
		string a = NormalizeItemKey(item.DisplayName);
		if (string.Equals(a, normalizedTarget, StringComparison.Ordinal))
		{
			return true;
		}
		string a2 = NormalizeItemKey(item.Name);
		if (string.Equals(a2, normalizedTarget, StringComparison.Ordinal))
		{
			return true;
		}
		if (string.IsNullOrWhiteSpace(canonicalTarget))
		{
			return false;
		}
		string a3 = NormalizeSupplyCandidate(item.DisplayName);
		if (string.Equals(a3, canonicalTarget, StringComparison.Ordinal))
		{
			return true;
		}
		string a4 = NormalizeSupplyCandidate(item.Name);
		return string.Equals(a4, canonicalTarget, StringComparison.Ordinal);
	}

	private static string NormalizeTemplate(string templateId)
	{
		string text = (templateId ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"gather_crop" => "gather_crop", 
			"deliver_item" => "deliver_item", 
			"mine_resource" => "mine_resource", 
			"social_visit" => "social_visit", 
			_ => "gather_crop", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string NormalizeUrgency(string urgency)
	{
		string text = (urgency ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result;
		if (text == "high")
		{
			result = "high";
		}
		else
		{
			result = ((!(text == "medium")) ? "low" : "medium");
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static (int Count, int MinRewardGold, int ExpiresDelta) BoundsForTemplateAndUrgency(string templateId, string urgency)
	{
		if (1 == 0)
		{
		}
		(int, int, int) result;
		switch (templateId)
		{
		case "social_visit":
		{
			if (1 == 0)
			{
			}
			(int, int, int) tuple;
			if (urgency == "high")
			{
				tuple = (1, 400, 2);
			}
			else
			{
				tuple = ((!(urgency == "medium")) ? (1, 220, 4) : (1, 300, 3));
			}
			if (1 == 0)
			{
			}
			result = tuple;
			break;
		}
		case "mine_resource":
		{
			if (1 == 0)
			{
			}
			(int, int, int) tuple;
			if (urgency == "high")
			{
				tuple = (20, 800, 2);
			}
			else
			{
				tuple = ((!(urgency == "medium")) ? (10, 450, 4) : (14, 600, 3));
			}
			if (1 == 0)
			{
			}
			result = tuple;
			break;
		}
		case "deliver_item":
		{
			if (1 == 0)
			{
			}
			(int, int, int) tuple;
			if (urgency == "high")
			{
				tuple = (18, 650, 2);
			}
			else
			{
				tuple = ((!(urgency == "medium")) ? (10, 360, 4) : (14, 500, 3));
			}
			if (1 == 0)
			{
			}
			result = tuple;
			break;
		}
		default:
		{
			if (1 == 0)
			{
			}
			(int, int, int) tuple;
			if (urgency == "high")
			{
				tuple = (25, 700, 2);
			}
			else
			{
				tuple = ((!(urgency == "medium")) ? (14, 350, 4) : (20, 500, 3));
			}
			if (1 == 0)
			{
			}
			result = tuple;
			break;
		}
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static int ComputeRewardGold(SaveState state, string templateId, string target, string urgency, int count, int minRewardGold)
	{
		if (string.Equals(templateId, "social_visit", StringComparison.OrdinalIgnoreCase))
		{
			return minRewardGold;
		}
		int val = ResolveTargetUnitValue(state, templateId, target);
		int num = Math.Max(1, val) * Math.Max(1, count);
		int val2 = RoundUpToStep(num, 25);
		float num2 = ResolveRewardMultiplier(templateId, urgency);
		int value = (int)MathF.Round((float)num * num2);
		int val3 = RoundToNearest(value, 25);
		return Math.Clamp(Math.Max(minRewardGold, Math.Max(val2, val3)), minRewardGold, 12000);
	}

	private static float ResolveRewardMultiplier(string templateId, string urgency)
	{
		if (1 == 0)
		{
		}
		float result;
		if (!(templateId == "mine_resource"))
		{
			if (templateId == "deliver_item")
			{
				if (1 == 0)
				{
				}
				float num;
				if (urgency == "high")
				{
					num = 0.9f;
				}
				else
				{
					num = ((!(urgency == "medium")) ? 0.6f : 0.75f);
				}
				if (1 == 0)
				{
				}
				result = num;
			}
			else
			{
				if (1 == 0)
				{
				}
				float num;
				if (urgency == "high")
				{
					num = 0.85f;
				}
				else
				{
					num = ((!(urgency == "medium")) ? 0.55f : 0.7f);
				}
				if (1 == 0)
				{
				}
				result = num;
			}
		}
		else
		{
			if (1 == 0)
			{
			}
			float num;
			if (urgency == "high")
			{
				num = 1.05f;
			}
			else
			{
				num = ((!(urgency == "medium")) ? 0.75f : 0.9f);
			}
			if (1 == 0)
			{
			}
			result = num;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static int ResolveTargetUnitValue(SaveState state, string templateId, string target)
	{
		int value;
		if (string.Equals(templateId, "mine_resource", StringComparison.OrdinalIgnoreCase))
		{
			return ResourceUnitValues.TryGetValue(target, out value) ? value : 75;
		}
		if (state.Economy.Crops.TryGetValue(target, out CropEconomyEntry value2))
		{
			if (value2.PriceToday > 0)
			{
				return value2.PriceToday;
			}
			if (value2.BasePrice > 0)
			{
				return value2.BasePrice;
			}
		}
		IReadOnlyDictionary<string, VanillaCropEntry> entries = VanillaCropCatalog.GetEntries();
		if (entries.TryGetValue(target, out var value3) && value3.BasePrice > 0)
		{
			return value3.BasePrice;
		}
		if (SupplyUnitValues.TryGetValue(target, out var value4))
		{
			return value4;
		}
		return 80;
	}

	private static int RoundToNearest(int value, int step)
	{
		if (step <= 1)
		{
			return Math.Max(0, value);
		}
		return (int)MathF.Round((float)value / (float)step) * step;
	}

	private static int RoundUpToStep(int value, int step)
	{
		if (step <= 1)
		{
			return Math.Max(0, value);
		}
		int num = Math.Max(0, value);
		return (num + step - 1) / step * step;
	}

	private static string NormalizeTargetForTemplate(SaveState state, string templateId, string rawTarget, string? fallbackSeed = null)
	{
		string text = NormalizeSupplyCandidate(rawTarget);
		string text2 = NormalizeNpcTarget(rawTarget);
		if (1 == 0)
		{
		}
		string result = templateId switch
		{
			"gather_crop" => NormalizeSupplyTargetOrFallback(state, text, fallbackSeed), 
			"deliver_item" => NormalizeSupplyTargetOrFallback(state, text, fallbackSeed), 
			"mine_resource" => ValidResources.Contains(text) ? text : SelectFallbackMineResourceTarget(state, fallbackSeed), 
			"social_visit" => ValidNpcTargets.Contains(text2) ? text2 : SelectFallbackVisitTarget(state, fallbackSeed), 
			_ => NormalizeSupplyTargetOrFallback(state, text, fallbackSeed), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string NormalizeSupplyTargetOrFallback(SaveState state, string candidate, string? fallbackSeed = null)
	{
		HashSet<string> validSupplyItems = GetValidSupplyItems(state);
		if (validSupplyItems.Contains(candidate))
		{
			return candidate;
		}
		return SelectFallbackSupplyTarget(state, fallbackSeed);
	}

	private static string NormalizeSupplyCandidate(string? rawTarget)
	{
		string text = StripRequestedCountTokens(rawTarget);
		string text2 = text.Replace(" ", "_", StringComparison.Ordinal).Trim('"', '\'', '.', ',', '!', '?', ';', ':');
		if (SupplyAliases.TryGetValue(text2, out string value))
		{
			return value;
		}
		IReadOnlyDictionary<string, VanillaCropEntry> entries = VanillaCropCatalog.GetEntries();
		if (entries.ContainsKey(text2) || SupplementalSupplyItems.Contains(text2) || ValidResources.Contains(text2))
		{
			return text2;
		}
		if (text2.EndsWith("ies", StringComparison.Ordinal) && text2.Length > 3)
		{
			string text3 = text2;
			string text4 = text3.Substring(0, text3.Length - 3) + "y";
			if (SupplyAliases.TryGetValue(text4, out string value2))
			{
				return value2;
			}
			if (entries.ContainsKey(text4) || SupplementalSupplyItems.Contains(text4) || ValidResources.Contains(text4))
			{
				return text4;
			}
			return text4;
		}
		if (text2.EndsWith("s", StringComparison.Ordinal) && text2.Length > 1)
		{
			string text3 = text2;
			string text5 = text3.Substring(0, text3.Length - 1);
			if (SupplyAliases.TryGetValue(text5, out string value3))
			{
				return value3;
			}
			if (entries.ContainsKey(text5) || SupplementalSupplyItems.Contains(text5) || ValidResources.Contains(text5))
			{
				return text5;
			}
			return text5;
		}
		return text2;
	}

	private static string SelectFreshSupplyTarget(SaveState state, string? preferredTarget, string? fallbackSeed = null)
	{
		HashSet<string> validSupplyItems = GetValidSupplyItems(state);
		List<string> list = new List<string>();
		string item = NormalizeSupplyCandidate(preferredTarget);
		if (validSupplyItems.Contains(item))
		{
			list.Add(item);
		}
		list.AddRange(from kv in state.Economy.Crops
			where validSupplyItems.Contains(kv.Key)
			orderby kv.Value.ScarcityBonus descending, kv.Value.DemandFactor descending, kv.Value.SupplyPressureFactor descending
			select NormalizeSupplyCandidate(kv.Key));
		list.AddRange(GetSeasonalFallbackSupplyItems(state.Calendar.Season));
		List<string> list2 = list.Where((string c) => !string.IsNullOrWhiteSpace(c)).Where(validSupplyItems.Contains).Distinct(StringComparer.OrdinalIgnoreCase)
			.ToList();
		foreach (string item2 in list2)
		{
			if (!IsQuestTargetRecentlyUsed(state, "gather_crop", item2))
			{
				return item2;
			}
		}
		if (list2.Count > 0)
		{
			List<string> list3 = list2.Take(Math.Min(6, list2.Count)).ToList();
			int diversifiedFallbackIndex = GetDiversifiedFallbackIndex(list3.Count, fallbackSeed, state.Calendar.Day);
			return list3[diversifiedFallbackIndex];
		}
		return SelectFallbackSupplyTarget(state, fallbackSeed);
	}

	private static string SelectFreshVisitTarget(SaveState state, string? preferredTarget, string? fallbackSeed = null)
	{
		string item = NormalizeNpcTarget(preferredTarget);
		List<string> list = new List<string>();
		if (ValidNpcTargets.Contains(item))
		{
			list.Add(item);
		}
		list.AddRange(ValidNpcTargets.OrderBy((string n) => n, StringComparer.OrdinalIgnoreCase));
		List<string> list2 = list.Where((string c) => !string.IsNullOrWhiteSpace(c)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		foreach (string item2 in list2)
		{
			if (!IsQuestTargetRecentlyUsed(state, "social_visit", item2))
			{
				return item2;
			}
		}
		if (list2.Count == 0)
		{
			return "lewis";
		}
		int diversifiedFallbackIndex = GetDiversifiedFallbackIndex(list2.Count, fallbackSeed, state.Calendar.Day);
		return list2[diversifiedFallbackIndex];
	}

	private static string TrySelectEventDerivedSupplyTarget(SaveState state)
	{
		List<TownMemoryEvent> list = (from ev in state.TownMemory.Events
			where ev.Day >= state.Calendar.Day - 1
			orderby ev.Severity descending, ev.Day descending
			select ev).ToList();
		if (list.Count == 0)
		{
			return string.Empty;
		}
		HashSet<string> validSupplyItems = GetValidSupplyItems(state);
		List<string> list2 = validSupplyItems.OrderByDescending((string item) => item.Length).ThenBy((string item) => item, StringComparer.OrdinalIgnoreCase).ToList();
		foreach (TownMemoryEvent item in list)
		{
			string[] array = item.Tags ?? Array.Empty<string>();
			foreach (string rawTarget in array)
			{
				string text = NormalizeSupplyCandidate(rawTarget);
				if (validSupplyItems.Contains(text))
				{
					return text;
				}
			}
			foreach (string item2 in list2)
			{
				if (item.Summary.Contains(item2.Replace("_", " ", StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase) || item.Summary.Contains(item2, StringComparison.OrdinalIgnoreCase))
				{
					return item2;
				}
			}
		}
		return string.Empty;
	}

	private static string TrySelectEventDerivedVisitTarget(SaveState state)
	{
		List<TownMemoryEvent> list = (from ev in state.TownMemory.Events
			where ev.Day >= state.Calendar.Day - 1
			orderby ev.Severity descending, ev.Day descending
			select ev).ToList();
		if (list.Count == 0)
		{
			return string.Empty;
		}
		foreach (TownMemoryEvent item in list)
		{
			string[] array = item.Tags ?? Array.Empty<string>();
			foreach (string rawTarget in array)
			{
				string text = NormalizeNpcTarget(rawTarget);
				if (ValidNpcTargets.Contains(text))
				{
					return text;
				}
			}
			foreach (string validNpcTarget in ValidNpcTargets)
			{
				string value = QuestTextHelper.PrettyName(validNpcTarget);
				if (item.Summary.Contains(value, StringComparison.OrdinalIgnoreCase))
				{
					return validNpcTarget;
				}
			}
		}
		return string.Empty;
	}

	private static bool IsQuestTargetRecentlyUsed(SaveState state, string templateId, string target)
	{
		if (string.IsNullOrWhiteSpace(templateId) || string.IsNullOrWhiteSpace(target))
		{
			return false;
		}
		string normalizedTemplate = templateId.Trim().ToLowerInvariant();
		string normalizedTarget = target.Trim().ToLowerInvariant();
		return state.Quests.Available.Any(Match) || state.Quests.Active.Any(Match) || state.Quests.Completed.TakeLast(8).Any(Match) || state.Quests.Failed.TakeLast(8).Any(Match);
		bool Match(QuestEntry quest)
		{
			return quest.TemplateId.Equals(normalizedTemplate, StringComparison.OrdinalIgnoreCase) && quest.TargetItem.Equals(normalizedTarget, StringComparison.OrdinalIgnoreCase);
		}
	}

	private static string SelectFallbackSupplyTarget(SaveState state, string? fallbackSeed = null)
	{
		HashSet<string> validSupplyItems = GetValidSupplyItems(state);
		List<string> list = (from kv in state.Economy.Crops
			where validSupplyItems.Contains(kv.Key)
			orderby kv.Value.ScarcityBonus descending, kv.Value.DemandFactor descending, kv.Value.SupplyPressureFactor descending
			select NormalizeSupplyCandidate(kv.Key)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		list.AddRange(GetSeasonalFallbackSupplyItems(state.Calendar.Season).Where(validSupplyItems.Contains));
		if (list.Count > 0)
		{
			List<string> list2 = list.Take(Math.Min(6, list.Count)).ToList();
			int diversifiedFallbackIndex = GetDiversifiedFallbackIndex(list2.Count, fallbackSeed, state.Calendar.Day);
			return list2[diversifiedFallbackIndex];
		}
		string text = GetSeasonalFallbackSupplyItems(state.Calendar.Season).FirstOrDefault(validSupplyItems.Contains);
		if (!string.IsNullOrWhiteSpace(text))
		{
			return text;
		}
		string text2 = validSupplyItems.OrderBy((string v) => v, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
		return string.IsNullOrWhiteSpace(text2) ? "parsnip" : text2;
	}

	private static string SelectFallbackMineResourceTarget(SaveState state, string? fallbackSeed = null)
	{
		List<string> list = (from kv in state.Economy.Crops
			where ValidResources.Contains(kv.Key)
			orderby kv.Value.ScarcityBonus descending, kv.Value.DemandFactor descending, kv.Value.SupplyPressureFactor descending
			select NormalizeSupplyCandidate(kv.Key)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		list.AddRange(ValidResources.OrderBy((string v) => v, StringComparer.OrdinalIgnoreCase));
		if (list.Count == 0)
		{
			return "copper_ore";
		}
		List<string> list2 = list.Take(Math.Min(6, list.Count)).ToList();
		int diversifiedFallbackIndex = GetDiversifiedFallbackIndex(list2.Count, fallbackSeed, state.Calendar.Day);
		return list2[diversifiedFallbackIndex];
	}

	private static string SelectFallbackVisitTarget(SaveState state, string? fallbackSeed = null)
	{
		List<string> list = ValidNpcTargets.OrderBy((string n) => n, StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count == 0)
		{
			return "lewis";
		}
		int diversifiedFallbackIndex = GetDiversifiedFallbackIndex(list.Count, fallbackSeed, state.Calendar.Day);
		return list[diversifiedFallbackIndex];
	}

	private static int GetDiversifiedFallbackIndex(int count, string? seed, int day)
	{
		if (count <= 1)
		{
			return 0;
		}
		if (!string.IsNullOrWhiteSpace(seed))
		{
			int num = Math.Abs(seed.GetHashCode());
			return num % count;
		}
		return Math.Abs(day) % count;
	}

	private static string BuildSocialVisitFactKey(string questId)
	{
		return "quest:" + questId + ":social_visit:visited";
	}

	private static bool HasRecordedSocialVisit(SaveState state, QuestEntry quest)
	{
		string key = BuildSocialVisitFactKey(quest.QuestId);
		FactValue value;
		return state.Facts.Facts.TryGetValue(key, out value) && value.Value;
	}

	private static string NormalizeNpcTarget(string? rawTarget)
	{
		string text = StripRequestedCountTokens(rawTarget);
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = text.Trim().ToLowerInvariant().Replace(" ", "_", StringComparison.Ordinal)
			.Replace("-", "_", StringComparison.Ordinal)
			.Replace(".", string.Empty, StringComparison.Ordinal)
			.Replace("'", string.Empty, StringComparison.Ordinal)
			.Trim('"', '\'', '.', ',', '!', '?', ';', ':');
		if (text2.StartsWith("mr_", StringComparison.Ordinal))
		{
			string text3 = text2;
			text2 = text3.Substring(3, text3.Length - 3);
		}
		else if (text2.StartsWith("mrs_", StringComparison.Ordinal))
		{
			string text3 = text2;
			text2 = text3.Substring(4, text3.Length - 4);
		}
		else if (text2.StartsWith("ms_", StringComparison.Ordinal))
		{
			string text3 = text2;
			text2 = text3.Substring(3, text3.Length - 3);
		}
		return text2;
	}

	private static int? TryExtractRequestedCount(string? rawTarget)
	{
		if (string.IsNullOrWhiteSpace(rawTarget))
		{
			return null;
		}
		Match match = Regex.Match(rawTarget, "(?:^|[\\s_])(?:x\\s*)?(\\d{1,3})(?:\\s*x)?(?:$|[\\s_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		if (!match.Success)
		{
			return null;
		}
		if (!int.TryParse(match.Groups[1].Value, out var result))
		{
			return null;
		}
		if (result <= 0)
		{
			return null;
		}
		return Math.Min(result, 99);
	}

	private static int ResolveRequestedCountForTemplate(string templateId, int requestedCount, int fallbackCount)
	{
		int value = Math.Clamp(requestedCount, 1, 99);
		if (1 == 0)
		{
		}
		int result = templateId switch
		{
			"social_visit" => 1, 
			"mine_resource" => Math.Clamp(value, 5, 30), 
			"deliver_item" => Math.Clamp(value, 3, 25), 
			"gather_crop" => Math.Clamp(value, 5, 30), 
			_ => fallbackCount, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string StripRequestedCountTokens(string? rawTarget)
	{
		if (string.IsNullOrWhiteSpace(rawTarget))
		{
			return string.Empty;
		}
		string input = rawTarget.Trim().ToLowerInvariant().Replace("_", " ", StringComparison.Ordinal)
			.Replace("-", " ", StringComparison.Ordinal);
		input = Regex.Replace(input, "(?:^|[\\s])(x\\s*)?\\d{1,3}(\\s*x)?(?=$|[\\s])", " ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		input = Regex.Replace(input, "\\b(?:about|around|roughly|approx|approximately|some|few|several|a|an|the|of|qty|quantity|amount|items?)\\b", " ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		return Regex.Replace(input, "\\s+", " ", RegexOptions.CultureInvariant).Trim();
	}

	private static HashSet<string> GetValidSupplyItems(SaveState state)
	{
		HashSet<string> accessibleSupplyItems = QuestAccessHelper.GetAccessibleSupplyItems(state);
		foreach (string supplementalSupplyItem in SupplementalSupplyItems)
		{
			if (QuestAccessHelper.IsLikelyAccessibleNow(supplementalSupplyItem, state))
			{
				accessibleSupplyItems.Add(supplementalSupplyItem);
			}
		}
		foreach (string validResource in ValidResources)
		{
			accessibleSupplyItems.Add(validResource);
		}
		return accessibleSupplyItems;
	}

	private static IEnumerable<string> GetSeasonalFallbackSupplyItems(string? season)
	{
		string text = (season ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string[] result = text switch
		{
			"spring" => new string[8] { "parsnip", "potato", "cauliflower", "wild_horseradish", "daffodil", "leek", "dandelion", "sunfish" }, 
			"summer" => new string[8] { "tomato", "blueberry", "melon", "corn", "spice_berry", "sweet_pea", "tuna", "tilapia" }, 
			"fall" => new string[8] { "pumpkin", "cranberry", "wheat", "yam", "blackberry", "hazelnut", "salmon", "walleye" }, 
			_ => new string[8] { "wheat", "winter_root", "crystal_fruit", "snow_yam", "crocus", "holly", "squid", "tuna" }, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static void ApplyRewards(SaveState state, QuestEntry quest)
	{
		int num = Math.Clamp(quest.RewardGold / 250, 1, 5);
		state.Social.TownSentiment.Economy = Math.Clamp(state.Social.TownSentiment.Economy + num, -100, 100);
		if (!string.IsNullOrWhiteSpace(quest.Issuer))
		{
			state.Social.NpcReputation.TryGetValue(quest.Issuer, out var value);
			state.Social.NpcReputation[quest.Issuer] = Math.Clamp(value + 3, -100, 100);
		}
		state.Telemetry.Daily.WorldMutations++;
	}
}
