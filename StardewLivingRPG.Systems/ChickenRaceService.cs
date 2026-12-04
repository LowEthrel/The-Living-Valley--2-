using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class ChickenRaceService
{
	private sealed record FixedChicken(string Name, string Archetype, float BaseSpeed, float BaseStamina, float BaseLuck, int BodyType);

	private const int MinRacers = 4;

	private const int MaxRacers = 5;

	private const float MinOdds = 1.5f;

	private const float MaxOdds = 10f;

	private const float BaseSpeedFactor = 0.002f;

	private const int RosterSize = 8;

	private const int FormSeed = 202;

	private const int MaxRecentHistory = 10;

	private const float MinEffectiveSpeed = 0.8f;

	private const float MaxEffectiveSpeed = 1.2f;

	private const float MinEffectiveStamina = 0.7f;

	private const float MaxEffectiveStamina = 1.3f;

	private const float MinEffectiveLuck = 0.9f;

	private const float MaxEffectiveLuck = 1.1f;

	private const float OddsNoise = 0.1f;

	private const int MinEventTick = 5;

	private const int MaxEventTick = 400;

	private const float LuckySurgeBias = 0.2f;

	private const float FinalStretchStart = 0.75f;

	private const int PhotoFinishTicks = 3;

	private const int StumbleSlowTicks = 3;

	private const float StumbleTickPenalty = 0.65f;

	private const float SurgeBoost = 1.5f;

	private const float OvertakeBoost = 1.3f;

	private const float ExhaustionPenalty = 0.6f;

	private const float BullyReach = 0.08f;

	private const float BullyDisruptChance = 0.15f;

	private const float BullyDisruptPenalty = 0.8f;

	private static readonly FixedChicken[] FixedRoster = new FixedChicken[8]
	{
		new FixedChicken("Feather Lightning", "Sprinter", 1.18f, 0.85f, 1f, 2),
		new FixedChicken("Dusk Runner", "Closer", 1f, 1.25f, 1f, 0),
		new FixedChicken("Old Yolks", "Steady", 1f, 1.1f, 1.02f, 0),
		new FixedChicken("Chaos Cluck", "Wild", 1.05f, 0.95f, 1.1f, 0),
		new FixedChicken("Bulk Beak", "Bully", 1.12f, 0.9f, 0.9f, 1),
		new FixedChicken("Fortuna", "Lucky", 0.92f, 1.05f, 1.1f, 0),
		new FixedChicken("Snowdrift", "Steady", 0.98f, 1.15f, 1.04f, 0),
		new FixedChicken("Rocket Rooster", "Sprinter", 1.15f, 0.95f, 0.98f, 2)
	};

	private static readonly string[] FormDescriptors = new string[6] { "Looking sharp", "Off today", "Ready to run", "Distracted lately", "Crowd favorite", "Flying under the radar" };

	private readonly IMonitor _monitor;

	private readonly ModConfig _config;

	public ChickenRaceService(IMonitor monitor, ModConfig config)
	{
		_monitor = monitor;
		_config = config;
	}

	public void SyncForToday(SaveState state)
	{
		int dayOfMonth = Game1.dayOfMonth;
		string text = Game1.currentSeason ?? "spring";
		int year = Game1.year;
		ChickenRaceState chickenRace = state.MiniGames.ChickenRace;
		if (chickenRace.LastRaceDay != dayOfMonth)
		{
			chickenRace.RacesToday = 0;
			chickenRace.LastRaceDay = dayOfMonth;
		}
	}

	public bool CanRaceToday(SaveState state)
	{
		SyncForToday(state);
		return state.MiniGames.ChickenRace.RacesToday < _config.MaxChickenRacesPerDay;
	}

	public int RacesRemainingToday(SaveState state)
	{
		SyncForToday(state);
		return Math.Max(0, _config.MaxChickenRacesPerDay - state.MiniGames.ChickenRace.RacesToday);
	}

	public RaceSession CreateNewRace(SaveState state, int raceNumber)
	{
		ChickenRaceState chickenRace = state.MiniGames.ChickenRace;
		EnsureRoster(chickenRace);
		EnsureDailyForms(chickenRace);
		int dayOfMonth = Game1.dayOfMonth;
		string season = Game1.currentSeason ?? "spring";
		int year = Game1.year;
		int num = ComputeRaceSeed(year, season, dayOfMonth, raceNumber);
		Random random = new Random(num);
		List<PersistentChicken> roster = chickenRace.Roster;
		int entrantCount = random.Next(4, 6);
		List<PersistentChicken> list = SelectEntrants(roster, chickenRace.DailyFeaturedChickenId, entrantCount, random);
		Dictionary<string, float> dictionary = new Dictionary<string, float>(StringComparer.Ordinal);
		foreach (DailyChickenForm item in chickenRace.DailyForms ?? new List<DailyChickenForm>())
		{
			dictionary[item.ChickenId] = item.FormModifier;
		}
		List<ChickenRacer> list2 = new List<ChickenRacer>(list.Count);
		foreach (PersistentChicken item2 in list)
		{
			dictionary.TryGetValue(item2.Id, out var value);
			list2.Add(new ChickenRacer
			{
				ChickenId = item2.Id,
				Archetype = item2.Archetype,
				Name = item2.Name,
				ColorVariant = item2.ColorVariant,
				BodyType = item2.BodyType,
				BaseSpeed = Math.Clamp(item2.BaseSpeed + value, 0.8f, 1.2f),
				Stamina = Math.Clamp(item2.BaseStamina + value, 0.7f, 1.3f),
				Luck = Math.Clamp(item2.BaseLuck + value, 0.9f, 1.1f),
				Odds = 2f
			});
		}
		foreach (ChickenRacer item3 in list2)
		{
			float x = item3.CalculateScore();
			float num2 = (float)(random.NextDouble() * 2.0 - 1.0) * 0.1f;
			float x2 = Math.Clamp(2f / MathF.Max(x, 0.01f) * (1f + num2), 1.5f, 10f);
			item3.Odds = MathF.Round(x2, 1);
		}
		RaceSession raceSession = new RaceSession
		{
			Racers = list2,
			RaceInProgress = false,
			RaceFinished = false,
			WinnerIndex = -1,
			RaceSeed = num,
			RaceNumber = raceNumber,
			PlayerBetIndex = -1,
			BetAmount = 0,
			EventTimeline = BuildEventTimeline(list, random),
			OwnerState = chickenRace
		};
		raceSession.InitializePositions();
		return raceSession;
	}

	public bool PlaceBet(RaceSession session, int chickenIndex, int amount, SaveState state)
	{
		if (session.RaceInProgress || session.RaceFinished)
		{
			return false;
		}
		if (chickenIndex < 0 || chickenIndex >= session.Racers.Count)
		{
			return false;
		}
		if (amount < _config.MinBetAmount || amount > _config.MaxBetAmount)
		{
			return false;
		}
		if (Game1.player.Money < amount)
		{
			return false;
		}
		Farmer player = Game1.player;
		player.Money -= amount;
		session.PlayerBetIndex = chickenIndex;
		session.BetAmount = amount;
		ChickenRaceState chickenRace = state.MiniGames.ChickenRace;
		chickenRace.RacesEntered++;
		chickenRace.TotalGoldLost += amount;
		return true;
	}

	public void StartRace(RaceSession session, SaveState state)
	{
		if (!session.RaceInProgress && !session.RaceFinished)
		{
			session.RaceInProgress = true;
			session.RaceFinished = false;
			session.WinnerIndex = -1;
			session.InitializePositions();
			state.MiniGames.ChickenRace.RacesToday++;
		}
	}

	public bool UpdateRace(RaceSession session)
	{
		if (!session.RaceInProgress || session.RaceFinished)
		{
			return false;
		}
		session.RaceTick++;
		int raceTick = session.RaceTick;
		int num = 17;
		float[] positions = session.Positions;
		foreach (float num2 in positions)
		{
			num = num * 31 + (int)(num2 * 10000f);
		}
		Random random = new Random(session.RaceSeed ^ num);
		List<ChickenRacer> racers = session.Racers;
		int count = racers.Count;
		float[] array = new float[count];
		for (int j = 0; j < count; j++)
		{
			ChickenRacer chickenRacer = racers[j];
			float num3 = session.Positions[j];
			if (!(num3 >= 1f))
			{
				float num4 = chickenRacer.BaseSpeed;
				if (num3 > 0.6f)
				{
					num4 *= chickenRacer.Stamina;
				}
				string archetype = chickenRacer.Archetype;
				if (1 == 0)
				{
				}
				float num5;
				if (archetype == "Sprinter")
				{
					num5 = 1.25f + -0.45f * num3;
				}
				else
				{
					num5 = ((!(archetype == "Closer")) ? 1f : (0.8f + 0.45f * num3));
				}
				if (1 == 0)
				{
				}
				float num6 = num5;
				string archetype2 = chickenRacer.Archetype;
				if (1 == 0)
				{
				}
				if (archetype2 == "Steady")
				{
					num5 = 0.05f;
				}
				else
				{
					num5 = ((!(archetype2 == "Wild")) ? 0.1f : 0.2f);
				}
				if (1 == 0)
				{
				}
				float num7 = num5;
				float num8 = ((float)random.NextDouble() - 0.5f) * num7 * chickenRacer.Luck;
				float num9 = (num4 * num6 + num8) * 0.002f;
				int value2;
				if (session.DistractedUntilTick.TryGetValue(chickenRacer.ChickenId, out var value) && raceTick <= value)
				{
					num9 = 0f;
				}
				else if (session.StumbleUntilTick.TryGetValue(chickenRacer.ChickenId, out value2) && raceTick <= value2)
				{
					num9 *= 0.5f;
				}
				if (num3 > 0.75f && session.ExhaustedChickenIds.Contains(chickenRacer.ChickenId))
				{
					num9 *= 0.6f;
				}
				array[j] = num9;
			}
		}
		ApplyBullyDisruptions(session, array, random);
		float[] preTickPositions = (float[])session.Positions.Clone();
		ApplyRaceEvents(session, array, preTickPositions, raceTick);
		AdvancePositions(session, array, raceTick);
		int num10 = -1;
		for (int k = 0; k < session.Positions.Length; k++)
		{
			if (session.Positions[k] >= 1f && (num10 < 0 || session.Positions[k] > session.Positions[num10]))
			{
				num10 = k;
			}
		}
		if (num10 >= 0)
		{
			FinalizeRace(session, num10, raceTick, array);
			session.WinnerIndex = num10;
			session.RaceFinished = true;
			session.RaceInProgress = false;
			return true;
		}
		return false;
	}

	public long ClaimWinnings(RaceSession session, SaveState state)
	{
		if (!session.RaceFinished || session.PlayerBetIndex < 0)
		{
			return 0L;
		}
		if (session.WinnerIndex != session.PlayerBetIndex)
		{
			return 0L;
		}
		ChickenRacer chickenRacer = session.Racers[session.PlayerBetIndex];
		int num = (int)((float)session.BetAmount * chickenRacer.Odds);
		Farmer player = Game1.player;
		player.Money += num;
		ChickenRaceState chickenRace = state.MiniGames.ChickenRace;
		chickenRace.RacesWon++;
		chickenRace.TotalGoldWon += num;
		int num2 = num - session.BetAmount;
		if (num2 > 0)
		{
			chickenRace.TotalGoldLost -= session.BetAmount;
		}
		session.PlayerBetIndex = -1;
		session.BetAmount = 0;
		return num;
	}

	public string BuildDebugSummary(SaveState state)
	{
		ChickenRaceState progress = state.MiniGames.ChickenRace;
		int value = RacesRemainingToday(state);
		List<PersistentChicken> roster = progress.Roster;
		PersistentChicken persistentChicken = ((roster != null) ? roster.FirstOrDefault((PersistentChicken chicken) => chicken.Id == progress.DailyFeaturedChickenId) : null);
		return $"ChickenRace | racesToday={progress.RacesToday}/{_config.MaxChickenRacesPerDay}, remaining={value}, won={progress.RacesWon}, entered={progress.RacesEntered}, goldWon={progress.TotalGoldWon}g, goldLost={progress.TotalGoldLost}g, roster={roster?.Count ?? 0}, featured={persistentChicken?.Name ?? "none"}";
	}

	public bool IsOnHotStreak(ChickenRaceState state, string chickenId)
	{
		List<RaceHistoryEntry> recentHistory = state.RecentHistory;
		if (recentHistory == null || recentHistory.Count <= 0)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		int num3 = recentHistory.Count - 1;
		while (num3 >= 0 && num2 < 3)
		{
			if (string.Equals(recentHistory[num3].WinnerChickenId, chickenId, StringComparison.Ordinal))
			{
				num++;
			}
			num3--;
			num2++;
		}
		return num >= 2;
	}

	public bool IsOnColdStreak(ChickenRaceState state, string chickenId)
	{
		List<RaceHistoryEntry> recentHistory = state.RecentHistory;
		if (recentHistory == null || recentHistory.Count < 3)
		{
			return false;
		}
		for (int num = recentHistory.Count - 1; num >= recentHistory.Count - 3; num--)
		{
			if (string.Equals(recentHistory[num].WinnerChickenId, chickenId, StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	public DailyChickenForm? TryGetDailyForm(ChickenRaceState state, string chickenId)
	{
		List<DailyChickenForm> dailyForms = state.DailyForms;
		if (dailyForms == null || dailyForms.Count <= 0)
		{
			return null;
		}
		foreach (DailyChickenForm dailyForm in state.DailyForms)
		{
			if (string.Equals(dailyForm.ChickenId, chickenId, StringComparison.Ordinal))
			{
				return dailyForm;
			}
		}
		return null;
	}

	private void EnsureRoster(ChickenRaceState progress)
	{
		Dictionary<string, PersistentChicken> dictionary = new Dictionary<string, PersistentChicken>(StringComparer.Ordinal);
		List<PersistentChicken> roster = progress.Roster;
		if (roster != null && roster.Count > 0)
		{
			foreach (PersistentChicken item in progress.Roster)
			{
				dictionary[item.Id] = item;
			}
		}
		List<PersistentChicken> list = new List<PersistentChicken>(8);
		for (int i = 0; i < 8; i++)
		{
			FixedChicken fixedChicken = FixedRoster[i];
			string text = $"hen_{i + 1}";
			dictionary.TryGetValue(text, out var value);
			list.Add(new PersistentChicken
			{
				Id = text,
				Name = fixedChicken.Name,
				Archetype = fixedChicken.Archetype,
				BaseSpeed = fixedChicken.BaseSpeed,
				BaseStamina = fixedChicken.BaseStamina,
				BaseLuck = fixedChicken.BaseLuck,
				ColorVariant = i,
				BodyType = fixedChicken.BodyType,
				Bio = BuildBio(fixedChicken.Archetype, fixedChicken.Name),
				CareerRaces = (value?.CareerRaces ?? 0),
				CareerWins = (value?.CareerWins ?? 0),
				CareerPlaces = (value?.CareerPlaces ?? 0),
				TotalGoldWonWith = (value?.TotalGoldWonWith ?? 0),
				TotalGoldLostAgainst = (value?.TotalGoldLostAgainst ?? 0),
				BiggestUpsetWinOdds = (value?.BiggestUpsetWinOdds ?? 0f)
			});
		}
		progress.Roster = list;
		_monitor.Log($"[chickenrace] persistent roster set: {list.Count} fixed chickens", (LogLevel)1);
	}

	private void EnsureDailyForms(ChickenRaceState progress)
	{
		int dayOfMonth = Game1.dayOfMonth;
		string text = Game1.currentSeason ?? "spring";
		int year = Game1.year;
		if (progress.FormDay == dayOfMonth && string.Equals(progress.FormSeason, text, StringComparison.Ordinal) && progress.FormYear == year)
		{
			List<DailyChickenForm> dailyForms = progress.DailyForms;
			if (dailyForms != null && dailyForms.Count > 0 && !string.IsNullOrEmpty(progress.DailyFeaturedChickenId))
			{
				return;
			}
		}
		List<PersistentChicken> roster = progress.Roster;
		if (roster == null || roster.Count <= 0)
		{
			return;
		}
		Random random = new Random(ComputeRaceSeed(year, text, dayOfMonth, 202));
		List<DailyChickenForm> list = new List<DailyChickenForm>(roster.Count);
		foreach (PersistentChicken item in roster)
		{
			list.Add(new DailyChickenForm
			{
				ChickenId = item.Id,
				FormModifier = -0.2f + (float)random.NextDouble() * 0.4f,
				Descriptor = FormDescriptors[random.Next(FormDescriptors.Length)]
			});
		}
		progress.DailyForms = list;
		progress.DailyFeaturedChickenId = roster[random.Next(roster.Count)].Id;
		progress.FormDay = dayOfMonth;
		progress.FormSeason = text;
		progress.FormYear = year;
		_monitor.Log($"[chickenrace] daily forms rolled ({year}/{text}/{dayOfMonth})", (LogLevel)0);
	}

	private static List<PersistentChicken> SelectEntrants(List<PersistentChicken> roster, string featuredId, int entrantCount, Random random)
	{
		List<PersistentChicken> selected = new List<PersistentChicken>();
		HashSet<string> chosen = new HashSet<string>(StringComparer.Ordinal);
		Add(FindChicken(roster, featuredId));
		Add(PickFromGroup(roster, chosen, (PersistentChicken chicken) =>
		{
			string archetype = chicken.Archetype;
			return (archetype == "Steady" || archetype == "Lucky") ? true : false;
		}, random));
		Add(PickFromGroup(roster, chosen, (PersistentChicken chicken) =>
		{
			string archetype = chicken.Archetype;
			return (archetype == "Wild" || archetype == "Bully") ? true : false;
		}, random));
		Add(PickFromGroup(roster, chosen, (PersistentChicken chicken) =>
		{
			string archetype = chicken.Archetype;
			return (archetype == "Sprinter" || archetype == "Closer") ? true : false;
		}, random));
		while (selected.Count < entrantCount && selected.Count < roster.Count)
		{
			Add(roster[random.Next(roster.Count)]);
		}
		return selected;
		void Add(PersistentChicken? chicken)
		{
			if (chicken != null && chosen.Add(chicken.Id))
			{
				selected.Add(chicken);
			}
		}
	}

	private static PersistentChicken? PickFromGroup(List<PersistentChicken> roster, HashSet<string> chosen, Func<PersistentChicken, bool> predicate, Random random)
	{
		List<PersistentChicken> list = new List<PersistentChicken>();
		foreach (PersistentChicken item in roster)
		{
			if (!chosen.Contains(item.Id) && predicate(item))
			{
				list.Add(item);
			}
		}
		return (list.Count == 0) ? null : list[random.Next(list.Count)];
	}

	private static List<RaceEvent> BuildEventTimeline(List<PersistentChicken> entrants, Random random)
	{
		List<RaceEvent> list = new List<RaceEvent>();
		int num = random.Next(2, 5);
		HashSet<int> hashSet = new HashSet<int>();
		List<string> list2 = new List<string>();
		foreach (PersistentChicken entrant in entrants)
		{
			if (entrant.Archetype == "Lucky")
			{
				list2.Add(entrant.Id);
			}
		}
		for (int i = 0; i < num; i++)
		{
			int num2;
			do
			{
				num2 = random.Next(5, 401);
			}
			while (!hashSet.Add(num2));
			string text = RollEventType(random);
			string targetChickenId = ((!(text == "Surge") || list2.Count <= 0 || !(random.NextDouble() < 0.20000000298023224)) ? entrants[random.Next(entrants.Count)].Id : list2[random.Next(list2.Count)]);
			list.Add(new RaceEvent
			{
				TimeStep = num2,
				Type = text,
				TargetChickenId = targetChickenId
			});
		}
		return list;
	}

	private static string RollEventType(Random random)
	{
		int num = random.Next(100);
		if (num < 30)
		{
			return "Stumble";
		}
		if (num < 60)
		{
			return "Surge";
		}
		if (num < 75)
		{
			return "Distraction";
		}
		if (num < 90)
		{
			return "OvertakeBoost";
		}
		return "Exhaustion";
	}

	private void ApplyBullyDisruptions(RaceSession session, float[] movements, Random random)
	{
		List<ChickenRacer> racers = session.Racers;
		for (int i = 0; i < racers.Count; i++)
		{
			if (racers[i].Archetype != "Bully" || session.Positions[i] >= 1f)
			{
				continue;
			}
			int num = -1;
			float num2 = 0.08f;
			for (int j = 0; j < racers.Count; j++)
			{
				if (j != i && !(session.Positions[j] >= 1f))
				{
					float num3 = session.Positions[j] - session.Positions[i];
					if (num3 > 0f && num3 <= num2)
					{
						num2 = num3;
						num = j;
					}
				}
			}
			if (num >= 0 && !(random.NextDouble() >= 0.15000000596046448))
			{
				movements[num] *= 0.8f;
			}
		}
	}

	private void ApplyRaceEvents(RaceSession session, float[] movements, float[] preTickPositions, int tick)
	{
		List<RaceEvent> eventTimeline = session.EventTimeline;
		if (eventTimeline == null || eventTimeline.Count <= 0)
		{
			return;
		}
		foreach (RaceEvent item in session.EventTimeline)
		{
			if (item.TimeStep != tick)
			{
				continue;
			}
			int num = FindEntrantIndex(session.Racers, item.TargetChickenId);
			if (num < 0 || session.Positions[num] >= 1f)
			{
				continue;
			}
			ChickenRacer chickenRacer = session.Racers[num];
			bool flag = true;
			switch (item.Type)
			{
			case "Stumble":
				movements[num] *= 0.65f;
				session.StumbleUntilTick[chickenRacer.ChickenId] = tick + 3;
				break;
			case "Surge":
				movements[num] *= 1.5f;
				break;
			case "Distraction":
				movements[num] = 0f;
				session.DistractedUntilTick[chickenRacer.ChickenId] = tick + 1;
				break;
			case "OvertakeBoost":
				if (HasCrossedAnOpponentThisTick(session, preTickPositions, movements, num))
				{
					movements[num] *= 1.3f;
					break;
				}
				flag = false;
				_monitor.Log($"[chickenrace] event OvertakeBoost @{tick}: {chickenRacer.Name} skipped (no overtake)", (LogLevel)1);
				break;
			case "Exhaustion":
				session.ExhaustedChickenIds.Add(chickenRacer.ChickenId);
				break;
			}
			if (flag)
			{
				_monitor.Log($"[chickenrace] event {item.Type} @{tick}: {chickenRacer.Name}", (LogLevel)1);
			}
		}
	}

	private static bool HasCrossedAnOpponentThisTick(RaceSession session, float[] preTickPositions, float[] movements, int targetIndex)
	{
		for (int i = 0; i < session.Racers.Count; i++)
		{
			if (i != targetIndex)
			{
				bool flag = preTickPositions[targetIndex] <= preTickPositions[i];
				bool flag2 = preTickPositions[targetIndex] + movements[targetIndex] > preTickPositions[i] + movements[i];
				if (flag & flag2)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void AdvancePositions(RaceSession session, float[] movements, int tick)
	{
		for (int i = 0; i < session.Positions.Length; i++)
		{
			session.Positions[i] = Math.Min(1f, session.Positions[i] + movements[i]);
		}
		for (int j = 0; j < session.Positions.Length; j++)
		{
			if (session.Positions[j] >= 1f && session.FinishTicks[j] < 0)
			{
				session.FinishTicks[j] = tick;
			}
		}
	}

	private void FinalizeRace(RaceSession session, int winnerIndex, int finishTick, float[] movements)
	{
		for (int i = 0; i < session.Racers.Count; i++)
		{
			if (session.FinishTicks[i] < 0)
			{
				float num = 1f - session.Positions[i];
				float num2 = MathF.Max(movements[i], 0.0001f);
				session.FinishTicks[i] = finishTick + Math.Max(1, (int)MathF.Ceiling(num / num2));
			}
		}
		List<int> list = (from index in Enumerable.Range(0, session.Racers.Count)
			orderby session.FinishTicks[index]
			select index).ThenByDescending((int num4) => session.Positions[num4]).ToList();
		if (list.Count >= 2)
		{
			int num3 = session.FinishTicks[list[1]] - session.FinishTicks[list[0]];
			if (num3 <= 3)
			{
				session.IsPhotoFinish = true;
				session.PhotoFinishNote = $"Photo finish! {session.Racers[list[1]].Name} finished {num3} tick(s) behind {session.Racers[list[0]].Name}.";
			}
		}
		UpdateCareerRecords(session, list, winnerIndex);
	}

	private void UpdateCareerRecords(RaceSession session, List<int> order, int winnerIndex)
	{
		ChickenRaceState ownerState = session.OwnerState;
		List<PersistentChicken> list = ownerState?.Roster;
		if (list == null || list.Count <= 0)
		{
			return;
		}
		foreach (ChickenRacer racer in session.Racers)
		{
			PersistentChicken persistentChicken = FindChicken(list, racer.ChickenId);
			if (persistentChicken != null)
			{
				persistentChicken.CareerRaces++;
			}
		}
		ChickenRacer chickenRacer = session.Racers[winnerIndex];
		PersistentChicken persistentChicken2 = FindChicken(list, chickenRacer.ChickenId);
		if (persistentChicken2 != null)
		{
			persistentChicken2.CareerWins++;
			persistentChicken2.BiggestUpsetWinOdds = Math.Max(persistentChicken2.BiggestUpsetWinOdds, chickenRacer.Odds);
		}
		for (int i = 1; i <= 2 && i < order.Count; i++)
		{
			ChickenRacer chickenRacer2 = session.Racers[order[i]];
			PersistentChicken persistentChicken3 = FindChicken(list, chickenRacer2.ChickenId);
			if (persistentChicken3 != null)
			{
				persistentChicken3.CareerPlaces++;
			}
		}
		if (session.PlayerBetIndex >= 0)
		{
			ChickenRacer chickenRacer3 = session.Racers[session.PlayerBetIndex];
			PersistentChicken persistentChicken4 = FindChicken(list, chickenRacer3.ChickenId);
			if (persistentChicken4 != null)
			{
				if (session.PlayerBetIndex == winnerIndex)
				{
					persistentChicken4.TotalGoldWonWith += (long)((float)session.BetAmount * chickenRacer.Odds);
				}
				else
				{
					persistentChicken4.TotalGoldLostAgainst += session.BetAmount;
				}
			}
		}
		ChickenRaceState chickenRaceState = ownerState;
		List<RaceHistoryEntry> list2 = chickenRaceState.RecentHistory ?? (chickenRaceState.RecentHistory = new List<RaceHistoryEntry>());
		list2.Add(new RaceHistoryEntry
		{
			Day = Game1.dayOfMonth,
			Season = (Game1.currentSeason ?? "spring"),
			Year = Game1.year,
			RaceNumber = session.RaceNumber,
			WinnerChickenId = chickenRacer.ChickenId,
			WinnerName = chickenRacer.Name,
			WinnerOdds = chickenRacer.Odds,
			PlayerWon = (session.PlayerBetIndex == winnerIndex)
		});
		if (list2.Count > 10)
		{
			list2.RemoveRange(0, list2.Count - 10);
		}
	}

	private static PersistentChicken? FindChicken(List<PersistentChicken> roster, string chickenId)
	{
		foreach (PersistentChicken item in roster)
		{
			if (string.Equals(item.Id, chickenId, StringComparison.Ordinal))
			{
				return item;
			}
		}
		return null;
	}

	private static int FindEntrantIndex(List<ChickenRacer> racers, string chickenId)
	{
		for (int i = 0; i < racers.Count; i++)
		{
			if (string.Equals(racers[i].ChickenId, chickenId, StringComparison.Ordinal))
			{
				return i;
			}
		}
		return -1;
	}

	private static string BuildBio(string archetype, string name)
	{
		if (1 == 0)
		{
		}
		string result = archetype switch
		{
			"Sprinter" => name + " explodes off the line, then remembers there is a nap scheduled.", 
			"Closer" => name + " lets everyone else burn out first. Patience wins races.", 
			"Steady" => name + " has run the same pace every day for as long as anyone remembers.", 
			"Wild" => $"Nobody, least of all {name}, knows what {name} will do next.", 
			"Bully" => name + " elbows first and never asks questions.", 
			"Lucky" => "Somehow things keep breaking " + name + "'s way. Somehow.", 
			_ => name + " is a chicken of few words and many feathers.", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static int ComputeRaceSeed(int year, string season, int day, int raceNumber)
	{
		int num = 17;
		num = num * 31 + year;
		num = num * 31 + day;
		num = num * 31 + raceNumber;
		foreach (char c in season)
		{
			num = num * 31 + c;
		}
		return num;
	}
}
