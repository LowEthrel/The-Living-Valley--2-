using System;
using System.Linq;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class AnchorEventService
{
	private const string TownHallFactKey = "anchor:town_hall_crisis:seen";

	private const string TownHallTriggeredDayKey = "anchor:town_hall_crisis:triggered_day";

	private const string TownHallCooldownKey = "anchor:town_hall_crisis:cooldown_until_day";

	private const string TownHallStatusTriggered = "anchor:town_hall_crisis:status:triggered";

	private const string TownHallStatusResolved = "anchor:town_hall_crisis:status:resolved";

	public bool TryTriggerEmergencyTownHall(SaveState state, out string note)
	{
		note = string.Empty;
		if (state.Calendar.Day < 7)
		{
			return false;
		}
		if (state.Social.TownSentiment.Economy > -30)
		{
			return false;
		}
		if (state.Facts.Facts.ContainsKey("anchor:town_hall_crisis:seen") && !state.Facts.Facts.ContainsKey("anchor:town_hall_crisis:status:resolved"))
		{
			return false;
		}
		if (TryReadIntFact(state, "anchor:town_hall_crisis:cooldown_until_day", out var value) && state.Calendar.Day <= value)
		{
			return false;
		}
		state.Facts.Facts.Remove("anchor:town_hall_crisis:status:resolved");
		state.Facts.Facts["anchor:town_hall_crisis:seen"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "anchor_event"
		};
		WriteIntFact(state, "anchor:town_hall_crisis:triggered_day", state.Calendar.Day);
		WriteIntFact(state, "anchor:town_hall_crisis:cooldown_until_day", state.Calendar.Day + 7);
		state.Facts.Facts["anchor:town_hall_crisis:status:triggered"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "anchor_event"
		};
		state.Telemetry.Daily.AnchorEventsTriggered++;
		string questId = $"quest_anchor_stabilizer_{state.Calendar.Day}";
		if (!state.Quests.Available.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)) && !state.Quests.Active.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)) && !state.Quests.Completed.Any((QuestEntry q) => q.QuestId.Equals(questId, StringComparison.OrdinalIgnoreCase)))
		{
			state.Quests.Available.Add(new QuestEntry
			{
				QuestId = questId,
				TemplateId = "deliver_item",
				Status = "available",
				Source = "anchor_event",
				Issuer = "lewis",
				ExpiresDay = state.Calendar.Day + 4,
				Summary = "Emergency Town Hall: Deliver mixed supplies to stabilize the local market.",
				TargetItem = "wheat",
				TargetCount = 10,
				RewardGold = 800
			});
		}
		state.Economy.MarketEvents.Add(new MarketEventEntry
		{
			Id = $"anchor_evt_{state.Calendar.Day}",
			Type = "anchor_recovery_push",
			Crop = "wheat",
			DeltaPct = 0.08f,
			StartDay = state.Calendar.Day + 1,
			EndDay = state.Calendar.Day + 2
		});
		note = "Town Hall Emergency: Mayor Lewis convened a market crisis meeting after sustained instability. Recovery measures begin tomorrow.";
		return true;
	}

	public void TryResolveEmergencyTownHall(SaveState state)
	{
		if (state.Facts.Facts.ContainsKey("anchor:town_hall_crisis:seen") && !state.Facts.Facts.ContainsKey("anchor:town_hall_crisis:status:resolved") && ((TryReadIntFact(state, "anchor:town_hall_crisis:triggered_day", out var triggeredDay) && state.Quests.Completed.Any((QuestEntry q) => q.QuestId.Equals($"quest_anchor_stabilizer_{triggeredDay}", StringComparison.OrdinalIgnoreCase))) || state.Social.TownSentiment.Economy >= -10))
		{
			state.Facts.Facts["anchor:town_hall_crisis:status:resolved"] = new FactValue
			{
				Value = true,
				SetDay = state.Calendar.Day,
				Source = "anchor_event"
			};
		}
	}

	private static bool TryReadIntFact(SaveState state, string key, out int value)
	{
		value = 0;
		if (!state.Facts.Facts.TryGetValue(key, out FactValue value2))
		{
			return false;
		}
		if (!int.TryParse(value2.Source ?? string.Empty, out value))
		{
			return false;
		}
		return true;
	}

	private static void WriteIntFact(SaveState state, string key, int value)
	{
		state.Facts.Facts[key] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = value.ToString()
		};
	}
}
