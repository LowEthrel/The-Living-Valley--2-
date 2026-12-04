using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcSocialEncounterService
{
	private readonly PairEmotionService _pairEmotionService;

	private readonly ModConfig _config;

	private readonly Dictionary<string, ActiveEncounter> _activeEncounters = new Dictionary<string, ActiveEncounter>(StringComparer.OrdinalIgnoreCase);

	private int _nextEncounterId;

	public NpcSocialEncounterService(PairEmotionService pairEmotionService, ModConfig config)
	{
		_pairEmotionService = pairEmotionService;
		_config = config;
	}

	public float ScoreEncounter(SaveState state, NPC speaker, NPC listener, AutonomyPlanBlock? block)
	{
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		if (speaker == null || listener == null)
		{
			return 0f;
		}
		if (((Character)speaker).currentLocation == null || ((Character)listener).currentLocation == null)
		{
			return 0f;
		}
		if (!string.Equals(((Character)speaker).currentLocation.Name, ((Character)listener).currentLocation.Name, StringComparison.OrdinalIgnoreCase))
		{
			return 0f;
		}
		NpcPairEmotionEntry orDefault = _pairEmotionService.GetOrDefault(state, ((Character)speaker).Name, ((Character)listener).Name);
		int num = TryGetAxis(orDefault, "friendship");
		int num2 = TryGetAxis(orDefault, "trust");
		int num3 = TryGetAxis(orDefault, "jealousy");
		int num4 = TryGetAxis(orDefault, "anger");
		float num5 = 0.22f;
		num5 += (float)num / 250f;
		num5 += (float)num2 / 300f;
		num5 -= (float)num3 / 350f;
		num5 -= (float)num4 / 300f;
		if (block != null && block.Type == AutonomyPlanBlockType.VisitNpc)
		{
			num5 += 0.3f;
		}
		else if (block != null && block.Type == AutonomyPlanBlockType.Socialize)
		{
			num5 += 0.18f;
		}
		else
		{
			AutonomyPlanBlockType? autonomyPlanBlockType = block?.Type;
			if (autonomyPlanBlockType.HasValue && autonomyPlanBlockType.GetValueOrDefault() == AutonomyPlanBlockType.BaseAnchor)
			{
				num5 += 0.22f;
			}
			else
			{
				bool flag;
				switch (block?.Type)
				{
				case AutonomyPlanBlockType.Rest:
				case AutonomyPlanBlockType.Wander:
				case AutonomyPlanBlockType.ReturnHome:
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					num5 += 0.14f;
				}
			}
		}
		num5 = ((!((Character)speaker).currentLocation.IsOutdoors) ? (num5 + 0.12f) : (num5 + 0.05f));
		float num6 = Math.Abs(((Character)speaker).Tile.X - ((Character)listener).Tile.X) + Math.Abs(((Character)speaker).Tile.Y - ((Character)listener).Tile.Y);
		num5 += Math.Max(0f, (6f - num6) / 20f);
		if (orDefault.Tension >= 30)
		{
			num5 += 0.1f;
		}
		string text = ((Character)speaker).currentLocation.Name ?? string.Empty;
		if (text.Contains("Saloon", StringComparison.OrdinalIgnoreCase))
		{
			num5 += 0.06f;
		}
		else if (text.Contains("House", StringComparison.OrdinalIgnoreCase) || text.Contains("Shop", StringComparison.OrdinalIgnoreCase))
		{
			num5 += 0.1f;
		}
		return Math.Clamp(num5, 0f, 1f);
	}

	public float ScoreEncounterByNames(SaveState state, string npcA, string npcB, string locationId, EncounterSource source)
	{
		NpcPairEmotionEntry orDefault = _pairEmotionService.GetOrDefault(state, npcA, npcB);
		int num = TryGetAxis(orDefault, "friendship");
		int num2 = TryGetAxis(orDefault, "trust");
		int tension = orDefault.Tension;
		float num3 = (float)Math.Abs(orDefault.Affinity) / 400f + (float)tension / 500f + (float)orDefault.Familiarity / 500f;
		if (1 == 0)
		{
		}
		float num4 = source switch
		{
			EncounterSource.PlannedVisit => 0.25f, 
			EncounterSource.EventConvergence => 0.15f, 
			_ => 0.05f, 
		};
		if (1 == 0)
		{
		}
		float num5 = num4;
		return Math.Clamp(num3 + num5 + 0.1f, 0f, 1f);
	}

	public bool ShouldStartEncounter(SaveState state, NPC speaker, NPC listener, AutonomyPlanBlock? block)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		if (((Character)speaker).currentLocation == null || ((Character)listener).currentLocation == null || !string.Equals(((Character)speaker).currentLocation.Name, ((Character)listener).currentLocation.Name, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		float num = Math.Abs(((Character)speaker).Tile.X - ((Character)listener).Tile.X);
		float num2 = Math.Abs(((Character)speaker).Tile.Y - ((Character)listener).Tile.Y);
		if (num + num2 > 8f)
		{
			return false;
		}
		float num3 = ScoreEncounter(state, speaker, listener, block);
		return num3 >= _config.AutonomyEncounterScoreThreshold;
	}

	public bool IsNpcInActiveEncounter(string npcId)
	{
		if (string.IsNullOrWhiteSpace(npcId))
		{
			return false;
		}
		return _activeEncounters.Values.Any((ActiveEncounter encounter) =>
		{
			EncounterPhase phase = encounter.Phase;
			bool flag = (uint)(phase - 4) <= 1u;
			return !flag && (string.Equals(encounter.NpcA, npcId, StringComparison.OrdinalIgnoreCase) || string.Equals(encounter.NpcB, npcId, StringComparison.OrdinalIgnoreCase));
		});
	}

	public void MarkStaging(string encounterId)
	{
		if (_activeEncounters.TryGetValue(encounterId, out ActiveEncounter value))
		{
			value.Phase = EncounterPhase.Staging;
		}
	}

	public void MarkTalking(string encounterId)
	{
		if (_activeEncounters.TryGetValue(encounterId, out ActiveEncounter value))
		{
			value.Phase = EncounterPhase.Talking;
		}
	}

	public ActiveEncounter? EvaluatePlannedVisit(SaveState state, AutonomyRuntimeState visitorRuntime, string hostNpcId, string locationId)
	{
		float num = ScoreEncounterByNames(state, visitorRuntime.NpcId, hostNpcId, locationId, EncounterSource.PlannedVisit);
		if (num < _config.AutonomyEncounterScoreThreshold - 0.005f)
		{
			return null;
		}
		return CreateEncounter(visitorRuntime.NpcId, hostNpcId, locationId, EncounterSource.PlannedVisit, num);
	}

	public ActiveEncounter? EvaluateOpportunistic(SaveState state, string npcA, string npcB, string locationId)
	{
		float num = ScoreEncounterByNames(state, npcA, npcB, locationId, EncounterSource.Opportunistic);
		if (num < _config.AutonomyEncounterScoreThreshold - 0.005f)
		{
			return null;
		}
		return CreateEncounter(npcA, npcB, locationId, EncounterSource.Opportunistic, num);
	}

	public void ProcessConsequences(SaveState state, ActiveEncounter encounter, string conversationTone)
	{
		if (encounter.Phase == EncounterPhase.Cancelled)
		{
			return;
		}
		encounter.Phase = EncounterPhase.Consequences;
		string text = (string.IsNullOrWhiteSpace(encounter.ArcOutcome) ? conversationTone : encounter.ArcOutcome);
		if (1 == 0)
		{
		}
		(string, int)[] array = text switch
		{
			"warm_long_talk" => new (string, int)[2]
			{
				("friendship", 3),
				("trust", 2)
			}, 
			"apology_softened" => new (string, int)[2]
			{
				("trust", 2),
				("awkwardness", -1)
			}, 
			"awkward_but_polite" => new (string, int)[2]
			{
				("awkwardness", 1),
				("trust", 1)
			}, 
			"practical_exchange" => new (string, int)[1] { ("trust", 2) }, 
			"friction_left_hanging" => new (string, int)[4]
			{
				("anger", 3),
				("awkwardness", 1),
				("avoidance_adjust", 2),
				("tension_adjust", 3)
			}, 
			"mystery_hook" => new (string, int)[3]
			{
				("jealousy", 1),
				("trust", -1),
				("tension_adjust", 1)
			}, 
			"rumor_shared" => new (string, int)[2]
			{
				("friendship", 1),
				("trust", 1)
			}, 
			"story_hook" => new (string, int)[2]
			{
				("friendship", 1),
				("trust", 1)
			}, 
			"unresolved_tension" => new (string, int)[3]
			{
				("anger", 2),
				("tension_adjust", 2),
				("awkwardness", 1)
			}, 
			"friendly" => new (string, int)[2]
			{
				("friendship", 2),
				("trust", 1)
			}, 
			"tense" => new (string, int)[2]
			{
				("anger", 2),
				("tension_adjust", 2)
			}, 
			"hostile" => new (string, int)[3]
			{
				("anger", 4),
				("avoidance_adjust", 3),
				("tension_adjust", 3)
			}, 
			_ => new (string, int)[1] { ("trust", 1) }, 
		};
		if (1 == 0)
		{
		}
		(string, int)[] array2 = array;
		NpcPairEmotionEntry orCreate = _pairEmotionService.GetOrCreate(state, encounter.NpcA, encounter.NpcB);
		(string, int)[] array3 = array2;
		for (int i = 0; i < array3.Length; i++)
		{
			var (text2, num) = array3[i];
			string reasonCode;
			if (text2 == "tension_adjust")
			{
				orCreate.Tension = Math.Clamp(orCreate.Tension + num, 0, 100);
				if (num != 0)
				{
					IncrementCounter(state.Telemetry.Daily.PairEmotionUpdatesByAxis, "tension");
				}
			}
			else if (text2 == "avoidance_adjust")
			{
				orCreate.Avoidance = Math.Clamp(orCreate.Avoidance + num, 0, 100);
				if (num != 0)
				{
					IncrementCounter(state.Telemetry.Daily.PairEmotionUpdatesByAxis, "avoidance");
				}
			}
			else if (_pairEmotionService.TryAdjustAxis(state, encounter.NpcA, encounter.NpcB, text2, num, out reasonCode))
			{
				IncrementCounter(state.Telemetry.Daily.PairEmotionUpdatesByAxis, text2);
			}
		}
		encounter.Phase = EncounterPhase.Complete;
		encounter.CompletedUtc = DateTime.UtcNow;
	}

	public IReadOnlyList<ActiveEncounter> GetActiveEncounters()
	{
		return _activeEncounters.Values.Where((ActiveEncounter e) =>
		{
			EncounterPhase phase = e.Phase;
			bool flag = (uint)(phase - 4) <= 1u;
			return !flag;
		}).ToList();
	}

	public ActiveEncounter? GetEncounter(string encounterId)
	{
		ActiveEncounter value;
		return _activeEncounters.TryGetValue(encounterId, out value) ? value : null;
	}

	public void CancelEncounter(string encounterId, string reason)
	{
		if (_activeEncounters.TryGetValue(encounterId, out ActiveEncounter value))
		{
			value.Phase = EncounterPhase.Cancelled;
			value.CompletedUtc = DateTime.UtcNow;
		}
	}

	public void ClearCompleted()
	{
		string[] array = _activeEncounters.Keys.ToArray();
		foreach (string key in array)
		{
			EncounterPhase phase = _activeEncounters[key].Phase;
			if ((uint)(phase - 4) <= 1u)
			{
				_activeEncounters.Remove(key);
			}
		}
	}

	public ActiveEncounter CreateEncounterDirect(string npcA, string npcB, string locationId, EncounterSource source, float preValidatedScore)
	{
		return CreateEncounter(npcA, npcB, locationId, source, preValidatedScore);
	}

	private ActiveEncounter CreateEncounter(string npcA, string npcB, string locationId, EncounterSource source, float score)
	{
		string text = $"enc_{++_nextEncounterId}";
		ActiveEncounter activeEncounter = new ActiveEncounter
		{
			EncounterId = text,
			NpcA = npcA,
			NpcB = npcB,
			LocationId = locationId,
			Source = source,
			Score = score,
			TurnDepth = ((source == EncounterSource.PlannedVisit) ? 5 : 4),
			StartedUtc = DateTime.UtcNow
		};
		_activeEncounters[text] = activeEncounter;
		return activeEncounter;
	}

	private static int TryGetAxis(NpcPairEmotionEntry pair, string axis)
	{
		int value;
		return pair.EmotionAxes.TryGetValue(axis, out value) ? value : 0;
	}

	private static void IncrementCounter(Dictionary<string, int> counters, string key)
	{
		string key2 = (string.IsNullOrWhiteSpace(key) ? "(unknown)" : key.Trim().ToLowerInvariant());
		counters.TryGetValue(key2, out var value);
		counters[key2] = value + 1;
	}
}
