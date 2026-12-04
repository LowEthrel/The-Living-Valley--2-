using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcAutonomyGoalEngine
{
	private readonly DestinationRegistryService _destinationRegistryService;

	private readonly NpcResidenceService _npcResidenceService;

	private readonly PairEmotionService _pairEmotionService;

	private readonly ModConfig _config;

	public NpcAutonomyGoalEngine(DestinationRegistryService destinationRegistryService, NpcResidenceService npcResidenceService, PairEmotionService pairEmotionService, ModConfig config)
	{
		_destinationRegistryService = destinationRegistryService;
		_npcResidenceService = npcResidenceService;
		_pairEmotionService = pairEmotionService;
		_config = config;
	}

	public NpcContextSnapshot BuildSnapshot(SaveState state, NPC npc, IEnumerable<NPC> nearbyNpcs)
	{
		string[] nearbyNpcIds = (from other in nearbyNpcs
			where other != null && !string.Equals(((Character)other).Name, ((Character)npc).Name, StringComparison.OrdinalIgnoreCase)
			select ((Character)other).Name ?? string.Empty into name
			where !string.IsNullOrWhiteSpace(name)
			select name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		string[] allWorldNpcIds = (from c in Utility.getAllCharacters()
			where c != null && !string.IsNullOrWhiteSpace(((Character)c).Name) && !string.Equals(((Character)c).Name, ((Character)npc).Name, StringComparison.OrdinalIgnoreCase)
			select ((Character)c).Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		NpcContextSnapshot npcContextSnapshot = new NpcContextSnapshot
		{
			NpcId = (((Character)npc).Name ?? string.Empty)
		};
		GameLocation currentLocation = ((Character)npc).currentLocation;
		object obj = ((currentLocation != null) ? currentLocation.Name : null);
		if (obj == null)
		{
			GameLocation currentLocation2 = Game1.currentLocation;
			obj = ((currentLocation2 != null) ? currentLocation2.Name : null) ?? "Town";
		}
		npcContextSnapshot.CurrentLocation = (string)obj;
		npcContextSnapshot.HomeLocation = _npcResidenceService.ResolveHomeLocation(((Character)npc).Name ?? string.Empty, Game1.locations, npc.DefaultMap ?? "Town");
		npcContextSnapshot.TimeOfDay = Game1.timeOfDay;
		npcContextSnapshot.Season = state.Calendar.Season;
		npcContextSnapshot.IsRaining = Game1.isRaining;
		npcContextSnapshot.IsFestivalDay = Game1.eventUp;
		npcContextSnapshot.RecentTownEventCount = Enumerable.Count(state.TownMemory.Events, (TownMemoryEvent ev) => state.Calendar.Day - ev.Day <= 2);
		npcContextSnapshot.NearbyNpcIds = nearbyNpcIds;
		npcContextSnapshot.AllWorldNpcIds = allWorldNpcIds;
		return npcContextSnapshot;
	}

	public List<ScoredAutonomyGoal> ScoreCandidateGoals(SaveState state, NPC npc, NpcContextSnapshot snapshot, IEnumerable<GameLocation> worldLocations)
	{
		List<ScoredAutonomyGoal> list = new List<ScoredAutonomyGoal>();
		float num = ResolveModeMultiplier(state.Config.Mode);
		List<GameLocation> worldLocations2 = worldLocations.ToList();
		int day = state.Calendar.Day;
		string npcId = ((Character)npc).Name ?? string.Empty;
		list.Add(new ScoredAutonomyGoal
		{
			GoalType = "wander",
			TargetLocation = _destinationRegistryService.ResolveFallbackLocation(snapshot.CurrentLocation, worldLocations2).LocationId,
			Reason = "stretch legs and take in the town",
			Score = 0.2f * num
		});
		list.Add(new ScoredAutonomyGoal
		{
			GoalType = "rest",
			TargetLocation = (string.IsNullOrWhiteSpace(snapshot.HomeLocation) ? snapshot.CurrentLocation : snapshot.HomeLocation),
			Reason = "take a quiet moment",
			Score = (snapshot.IsRaining ? 0.32f : 0.18f) * num
		});
		foreach (string nearbyNpcId in snapshot.NearbyNpcIds)
		{
			if (TryBuildVisitGoal(state, npcId, nearbyNpcId, snapshot, worldLocations2, isNearby: true, num, day, out ScoredAutonomyGoal goal))
			{
				list.Add(goal);
			}
		}
		HashSet<string> hashSet = new HashSet<string>(snapshot.NearbyNpcIds, StringComparer.OrdinalIgnoreCase);
		foreach (string allWorldNpcId in snapshot.AllWorldNpcIds)
		{
			if (!hashSet.Contains(allWorldNpcId) && TryBuildVisitGoal(state, npcId, allWorldNpcId, snapshot, worldLocations2, isNearby: false, num, day, out ScoredAutonomyGoal goal2))
			{
				list.Add(goal2);
			}
		}
		foreach (DestinationRegistryService.AutonomyLocation item in _destinationRegistryService.BuildLocations(worldLocations2))
		{
			if (!item.LocationId.Equals(snapshot.CurrentLocation, StringComparison.OrdinalIgnoreCase) && (item.RoleTags.Contains("square", StringComparer.OrdinalIgnoreCase) || item.RoleTags.Contains("saloon", StringComparer.OrdinalIgnoreCase) || item.RoleTags.Contains("nature", StringComparer.OrdinalIgnoreCase)))
			{
				list.Add(new ScoredAutonomyGoal
				{
					GoalType = "socialize",
					TargetLocation = item.LocationId,
					Reason = "wander toward a likely meeting place",
					Score = 0.12f * num
				});
			}
		}
		return list.OrderByDescending((ScoredAutonomyGoal scoredAutonomyGoal) => scoredAutonomyGoal.Score).ThenBy((ScoredAutonomyGoal scoredAutonomyGoal) => scoredAutonomyGoal.GoalType, StringComparer.OrdinalIgnoreCase).ThenBy((ScoredAutonomyGoal scoredAutonomyGoal) => scoredAutonomyGoal.TargetNpcId, StringComparer.OrdinalIgnoreCase)
			.ThenBy((ScoredAutonomyGoal scoredAutonomyGoal) => scoredAutonomyGoal.TargetLocation, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	private float ResolveModeMultiplier(string? mode)
	{
		string text = (mode ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		float result;
		if (text == "living_chaos")
		{
			result = _config.AutonomyIntensityChaos;
		}
		else
		{
			result = ((!(text == "story_depth")) ? _config.AutonomyIntensityCozy : _config.AutonomyIntensityStory);
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static int GetAxis(NpcPairEmotionEntry pair, string axis)
	{
		int value;
		return pair.EmotionAxes.TryGetValue(axis, out value) ? value : 0;
	}

	private bool TryBuildVisitGoal(SaveState state, string npcId, string targetNpcId, NpcContextSnapshot snapshot, List<GameLocation> worldLocations, bool isNearby, float modeMultiplier, int currentDay, out ScoredAutonomyGoal goal)
	{
		goal = new ScoredAutonomyGoal();
		if (string.IsNullOrWhiteSpace(npcId) || string.IsNullOrWhiteSpace(targetNpcId))
		{
			return false;
		}
		NpcPairEmotionEntry orDefault = _pairEmotionService.GetOrDefault(state, npcId, targetNpcId);
		int axis = GetAxis(orDefault, "friendship");
		int axis2 = GetAxis(orDefault, "trust");
		int axis3 = GetAxis(orDefault, "anger");
		int axis4 = GetAxis(orDefault, "jealousy");
		int familiarity = orDefault.Familiarity;
		int avoidance = orDefault.Avoidance;
		int tension = orDefault.Tension;
		bool flag = orDefault.ActiveFlags.Contains("grudge", StringComparer.OrdinalIgnoreCase);
		bool flag2 = orDefault.ActiveFlags.Contains("frequent_visitors", StringComparer.OrdinalIgnoreCase);
		int num = ((orDefault.LastInteractionDay <= 0) ? 99 : Math.Max(0, currentDay - orDefault.LastInteractionDay));
		string text = ResolveNpcLocation(targetNpcId, worldLocations, snapshot.CurrentLocation);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string pairKey = PairEmotionService.BuildPairKey(npcId, targetNpcId);
		float num2 = ResolvePairCooldownPenalty(state, pairKey, currentDay);
		float num3 = ResolveLocationCooldownPenalty(state, npcId, text, currentDay);
		float num4 = 0.08f;
		num4 += (float)axis / 240f;
		num4 += (float)axis2 / 320f;
		num4 += (float)Math.Min(familiarity, 50) / 500f;
		num4 += (flag2 ? 0.05f : 0f);
		num4 += (isNearby ? 0.08f : (-0.02f));
		float num5 = num4;
		int num6 = num;
		if (1 == 0)
		{
		}
		float num7;
		if (num6 <= 3)
		{
			num7 = ((num6 > 1) ? 0.03f : 0.06f);
		}
		else
		{
			num7 = ((num6 < 10 || axis + axis2 < 50) ? 0f : 0.04f);
		}
		if (1 == 0)
		{
		}
		num4 = num5 + num7;
		num4 -= (float)tension / 360f;
		num4 -= (float)axis3 / 320f;
		num4 -= (float)axis4 / 420f;
		num4 -= (float)avoidance / 220f;
		num4 -= (flag ? 0.14f : 0f);
		num4 -= num2;
		num4 -= num3;
		bool flag3 = flag || avoidance >= 45 || tension >= 55 || axis3 >= 45;
		DestinationRegistryService.AutonomyLocation autonomyLocation = _destinationRegistryService.ResolveFallbackLocation(text, worldLocations);
		if (_destinationRegistryService.TryResolveVisitLocation(state, npcId, targetNpcId, snapshot.TimeOfDay, worldLocations, out DestinationRegistryService.AutonomyLocation location, out string reasonCode))
		{
			state.Telemetry.Daily.HomeVisitsAllowed++;
			text = location.LocationId;
			if (num4 < _config.AutonomyEncounterScoreThreshold)
			{
				return false;
			}
			goal = new ScoredAutonomyGoal
			{
				GoalType = "visit_npc",
				TargetNpcId = targetNpcId,
				TargetLocation = text,
				Reason = ResolveVisitReason(axis, axis2, tension, avoidance, flag, isNearby),
				Score = Math.Clamp(num4 * modeMultiplier, 0f, 1f)
			};
			return true;
		}
		state.Telemetry.Daily.HomeVisitsDenied++;
		IncrementCounter(state.Telemetry.Daily.VisitDenialByReason, reasonCode);
		if ((!_config.AutonomyPrivateVisitFallbackToPublic | flag3) || string.IsNullOrWhiteSpace(autonomyLocation.LocationId))
		{
			IncrementCounter(state.Telemetry.Daily.AutonomyRejectByReason, reasonCode);
			return false;
		}
		text = autonomyLocation.LocationId;
		num4 -= 0.08f;
		goal = new ScoredAutonomyGoal
		{
			GoalType = "visit_npc",
			TargetNpcId = targetNpcId,
			TargetLocation = text,
			Reason = (flag ? "circle a neutral place before deciding whether to engage" : "look for them somewhere public first"),
			RejectReasonCode = reasonCode,
			RequiresPublicFallback = true,
			Score = Math.Clamp(num4 * modeMultiplier, 0f, 1f)
		};
		return goal.Score >= _config.AutonomyEncounterScoreThreshold;
	}

	private static float ResolvePairCooldownPenalty(SaveState state, string pairKey, int currentDay)
	{
		if (string.IsNullOrWhiteSpace(pairKey) || !state.Autonomy.VisitCooldownByPairKey.TryGetValue(pairKey, out var value))
		{
			return 0f;
		}
		int num = Math.Max(0, currentDay - value);
		if (1 == 0)
		{
		}
		float result = num switch
		{
			0 => 0.3f, 
			1 => 0.12f, 
			_ => 0f, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static float ResolveLocationCooldownPenalty(SaveState state, string npcId, string locationId, int currentDay)
	{
		if (string.IsNullOrWhiteSpace(npcId) || string.IsNullOrWhiteSpace(locationId))
		{
			return 0f;
		}
		string key = (npcId + "|" + locationId).ToLowerInvariant();
		if (!state.Autonomy.LocationCooldownByNpcKey.TryGetValue(key, out var value))
		{
			return 0f;
		}
		int num = Math.Max(0, currentDay - value);
		if (1 == 0)
		{
		}
		float result = num switch
		{
			0 => 0.18f, 
			1 => 0.06f, 
			_ => 0f, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string ResolveVisitReason(int friendship, int trust, int tension, int avoidance, bool hasGrudge, bool isNearby)
	{
		if (hasGrudge || tension >= 45)
		{
			return isNearby ? "press on a tense thread before it hardens" : "go settle unfinished tension in person";
		}
		if (avoidance >= 35)
		{
			return "test whether a careful check-in is still possible";
		}
		if (friendship + trust >= 85)
		{
			return isNearby ? "make time for someone they genuinely enjoy" : "cross town to spend time with someone important";
		}
		if (friendship + trust >= 45)
		{
			return "check in on someone familiar";
		}
		return "see if a small social visit leads anywhere";
	}

	private static void IncrementCounter(Dictionary<string, int> counters, string key)
	{
		string key2 = (string.IsNullOrWhiteSpace(key) ? "(unknown)" : key.Trim().ToLowerInvariant());
		counters.TryGetValue(key2, out var value);
		counters[key2] = value + 1;
	}

	private string ResolveNpcLocation(string npcId, IEnumerable<GameLocation> worldLocations, string fallbackLocation)
	{
		NPC characterFromName = Game1.getCharacterFromName(npcId, true, false);
		if (((characterFromName != null) ? ((Character)characterFromName).currentLocation : null) != null && !string.IsNullOrWhiteSpace(((Character)characterFromName).currentLocation.Name))
		{
			return ((Character)characterFromName).currentLocation.Name;
		}
		return _npcResidenceService.ResolveHomeLocation(npcId, worldLocations, fallbackLocation);
	}
}
