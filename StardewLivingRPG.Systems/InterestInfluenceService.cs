using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public static class InterestInfluenceService
{
	private static readonly string[] Groups = new string[4] { "farmers_circle", "shopkeepers_guild", "adventurers_club", "nature_keepers" };

	private static readonly (int Skill, string Group)[] SkillGroups = new (int, string)[5]
	{
		(0, "farmers_circle"),
		(1, "nature_keepers"),
		(2, "nature_keepers"),
		(3, "adventurers_club"),
		(4, "adventurers_club")
	};

	private const int QuestCompletionShift = 3;

	private const int SkillXpForSmallShift = 50;

	private const int SkillXpForLargeShift = 250;

	private const int ShippedItemsForSmallShift = 25;

	private const int ShippedItemsForLargeShift = 150;

	public static void ApplyQuestCompletion(SaveState state, QuestEntry quest)
	{
		if (InterestTextHelper.TryResolveQuestInterest(quest, out string interestId))
		{
			Shift(state, interestId, 3, "quest_" + quest.QuestId);
		}
	}

	public static void ApplyDailyActivity(SaveState state, Farmer player, int shippedItemCount)
	{
		EnsureGroups(state);
		SocialState social = state.Social;
		if (social.InterestSkillXp == null)
		{
			Dictionary<string, int> dictionary = (social.InterestSkillXp = new Dictionary<string, int>());
		}
		Dictionary<string, int> dictionary3 = Groups.ToDictionary((string group) => group, (string _) => 0);
		bool flag = state.Social.InterestSkillXp.Count > 0;
		(int, string)[] skillGroups = SkillGroups;
		for (int num = 0; num < skillGroups.Length; num++)
		{
			(int, string) tuple = skillGroups[num];
			int item = tuple.Item1;
			string item2 = tuple.Item2;
			string key = item.ToString();
			int num2 = player.experiencePoints[item];
			if (state.Social.InterestSkillXp.TryGetValue(key, out var value))
			{
				dictionary3[item2] += Math.Max(0, num2 - value);
			}
			state.Social.InterestSkillXp[key] = num2;
		}
		if (!flag)
		{
			return;
		}
		string[] groups = Groups;
		foreach (string text in groups)
		{
			int num4 = ((text == "shopkeepers_guild") ? ShiftForAmount(shippedItemCount, 25, 150) : ShiftForAmount(dictionary3[text], 50, 250));
			if (num4 > 0)
			{
				Shift(state, text, num4, $"day_{state.Calendar.Day}");
				continue;
			}
			int influence = state.Social.Interests[text].Influence;
			if (influence != 0)
			{
				state.Social.Interests[text].Influence = influence - Math.Sign(influence);
			}
		}
	}

	private static int ShiftForAmount(int amount, int smallThreshold, int largeThreshold)
	{
		if (amount >= largeThreshold)
		{
			return 2;
		}
		return (amount >= smallThreshold) ? 1 : 0;
	}

	private static void EnsureGroups(SaveState state)
	{
		string[] groups = Groups;
		foreach (string key in groups)
		{
			state.Social.Interests.TryAdd(key, new InterestState());
		}
	}

	private static void Shift(SaveState state, string group, int delta, string source)
	{
		EnsureGroups(state);
		InterestState interestState = state.Social.Interests[group];
		interestState.Influence = Math.Clamp(interestState.Influence + delta, -100, 100);
		state.Facts.Facts["interest:" + group + ":shifted:" + source] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "player_activity"
		};
	}
}
