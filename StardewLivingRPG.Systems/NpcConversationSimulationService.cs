using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcConversationSimulationService
{
	private readonly PairEmotionService _pairEmotionService;

	private readonly ModConfig _config;

	private static readonly HashSet<string> ChildNpcNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Jas", "Vincent", "Leo" };

	private static readonly HashSet<string> YoungNpcNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Abigail", "Alex", "Haley", "Sam", "Sebastian", "Maru", "Penny", "Emily" };

	private static readonly HashSet<string> ElderNpcNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Evelyn", "George", "Lewis", "Marnie", "Gunther", "Gus" };

	public NpcConversationSimulationService(PairEmotionService pairEmotionService, ModConfig config)
	{
		_pairEmotionService = pairEmotionService;
		_config = config;
	}

	public ConversationScenario BuildScenario(SaveState state, NPC speaker, NPC listener, AutonomyPlanBlock block)
	{
		NpcPairEmotionEntry orDefault = _pairEmotionService.GetOrDefault(state, ((Character)speaker).Name, ((Character)listener).Name);
		int axis = GetAxis(orDefault, "friendship");
		int axis2 = GetAxis(orDefault, "trust");
		int axis3 = GetAxis(orDefault, "anger");
		int axis4 = GetAxis(orDefault, "awkwardness");
		int axis5 = GetAxis(orDefault, "jealousy");
		int avoidance = orDefault.Avoidance;
		bool hasGrudge = orDefault.ActiveFlags.Contains("grudge", StringComparer.OrdinalIgnoreCase);
		string toneAtStart = ResolveTone(axis, axis2, axis3, axis4, axis5, avoidance, hasGrudge);
		string text = ResolvePurpose(block, axis, orDefault.Tension, avoidance, hasGrudge);
		int num = ResolveSoftTurnBudget(axis, axis2, axis4, avoidance, block.Type, ((Character)speaker).Name, ((Character)listener).Name);
		return new ConversationScenario
		{
			Purpose = text,
			PrimaryTopicTag = text,
			OpenerStyle = ResolveOpenerStyle(toneAtStart, block, ResolveAgeClass(((Character)speaker).Name), ((Character)speaker).Name),
			ToneAtStart = toneAtStart,
			ToneTrend = ResolveToneTrend(block, toneAtStart, orDefault, ((Character)speaker).Name, ((Character)listener).Name),
			ExitReason = ResolveExitReason(block, toneAtStart, ((Character)speaker).Name, ((Character)listener).Name),
			ArcOutcome = ResolveArcOutcome(toneAtStart, text, num),
			MinimumTurnExchanges = 4,
			PlannedTurnCount = num,
			RequiresClosing = _config.AutonomyRequireConversationClosing,
			SpeakerAgeClass = ResolveAgeClass(((Character)speaker).Name),
			ListenerAgeClass = ResolveAgeClass(((Character)listener).Name)
		};
	}

	public void InitializeEncounter(ActiveEncounter encounter, ConversationScenario scenario, AutonomyPlanBlock block, string initiatorNpcId)
	{
		encounter.Scenario = scenario;
		encounter.ConversationPhase = ConversationPhase.Approach;
		encounter.CurrentTopicTag = scenario.PrimaryTopicTag;
		encounter.CurrentTone = scenario.ToneAtStart;
		ActiveEncounter activeEncounter = encounter;
		float currentMomentum;
		if (scenario.ToneAtStart == "warm")
		{
			currentMomentum = 0.65f;
		}
		else
		{
			currentMomentum = ((scenario.ToneAtStart == "tense") ? 0.4f : 0.5f);
		}
		activeEncounter.CurrentMomentum = currentMomentum;
		encounter.MinimumTurnExchanges = scenario.MinimumTurnExchanges;
		encounter.BlockTypeContext = block.Type;
		encounter.BlockEndTime = block.EndTime;
		encounter.TurnBudgetSoftCap = scenario.PlannedTurnCount;
		encounter.ExitReason = scenario.ExitReason;
		encounter.ExitInitiatorNpcId = initiatorNpcId;
		encounter.ArcOutcome = scenario.ArcOutcome;
		encounter.HasMeaningfulOpening = false;
		encounter.HasGoodbyeExchange = false;
		encounter.HasMutualEngagement = false;
		encounter.HasExitStarted = false;
		encounter.LastSpeakerNpcId = string.Empty;
		encounter.LastMoveType = string.Empty;
		encounter.LastLineSummary = string.Empty;
		encounter.TurnsCompleted = 0;
	}

	public string ResolveOutcome(ActiveEncounter encounter)
	{
		if (encounter.HasGoodbyeExchange && encounter.HasMutualEngagement && encounter.CurrentTone == "warm")
		{
			return (encounter.TurnsCompleted >= Math.Max(4, encounter.TurnBudgetSoftCap)) ? "warm_long_talk" : "friendly";
		}
		if (encounter.CurrentTone == "tense")
		{
			return encounter.HasMutualEngagement ? "unresolved_tension" : "hostile";
		}
		if (encounter.CurrentTone == "awkward")
		{
			return "awkward_but_polite";
		}
		AutonomyPlanBlockType blockTypeContext = encounter.BlockTypeContext;
		if ((blockTypeContext == AutonomyPlanBlockType.Work || blockTypeContext == AutonomyPlanBlockType.Errand) ? true : false)
		{
			return "practical_exchange";
		}
		return encounter.ArcOutcome;
	}

	private int ResolveSoftTurnBudget(int friendship, int trust, int awkwardness, int avoidance, AutonomyPlanBlockType blockType, string speakerNpcId, string listenerNpcId)
	{
		int num = _config.AutonomyMinimumConversationTurns;
		if (friendship + trust >= 80)
		{
			num += 2;
		}
		if (awkwardness >= 30)
		{
			num--;
		}
		if (avoidance >= 35)
		{
			num--;
		}
		if (blockType == AutonomyPlanBlockType.VisitNpc)
		{
			num++;
		}
		if (IsDutyFirstNpc(speakerNpcId) || IsDutyFirstNpc(listenerNpcId))
		{
			num--;
		}
		return Math.Clamp(num, Math.Max(4, _config.AutonomyMinimumConversationTurns), _config.AutonomyMaximumConversationTurns);
	}

	private static string ResolvePurpose(AutonomyPlanBlock block, int friendship, int tension, int avoidance, bool hasGrudge)
	{
		AutonomyPlanBlockType type = block.Type;
		if (1 == 0)
		{
		}
		string result = type switch
		{
			AutonomyPlanBlockType.VisitNpc => hasGrudge ? "grievance" : ((avoidance >= 45) ? "guarded_check_in" : ((tension >= 45) ? "grievance" : ((tension >= 35) ? "conflict" : ((friendship >= 45) ? "gossip_visit" : ((friendship < 25) ? "check_in" : "visit"))))), 
			AutonomyPlanBlockType.Errand => (tension < 25) ? "work_coordination" : "work_strain", 
			AutonomyPlanBlockType.Work => (tension < 25) ? "work_coordination" : "work_strain", 
			AutonomyPlanBlockType.Socialize => (tension >= 30) ? "rumor_check" : ((friendship < 30) ? "check_in" : "gossip"), 
			_ => (tension >= 35) ? "awkward_encounter" : "check_in", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string ResolveTone(int friendship, int trust, int anger, int awkwardness, int jealousy, int avoidance, bool hasGrudge)
	{
		if (hasGrudge || avoidance >= 55)
		{
			return "frustrated";
		}
		if (anger >= 45)
		{
			return "frustrated";
		}
		if (jealousy >= 40)
		{
			return "suspicious";
		}
		if (anger >= 35 || jealousy >= 35)
		{
			return "tense";
		}
		if (awkwardness >= 30)
		{
			return "awkward";
		}
		if (friendship + trust >= 90)
		{
			return "excited";
		}
		if (friendship + trust >= 60)
		{
			return "warm";
		}
		return "neutral";
	}

	private static string ResolveOpenerStyle(string toneAtStart, AutonomyPlanBlock block, ConversationAgeClass age, string speakerNpcId)
	{
		if (IsDutyFirstNpc(speakerNpcId))
		{
			return "duty";
		}
		if (age == ConversationAgeClass.Elder)
		{
			return "formal";
		}
		if (toneAtStart == "frustrated" || toneAtStart == "suspicious")
		{
			return "blunt";
		}
		switch (toneAtStart)
		{
		case "excited":
			return "eager";
		case "warm":
			return "warm";
		default:
			if (block.Type != AutonomyPlanBlockType.Wander)
			{
				return "practical";
			}
			goto case "awkward";
		case "awkward":
			return "awkward";
		}
	}

	private static string ResolveToneTrend(AutonomyPlanBlock block, string toneAtStart, NpcPairEmotionEntry pair, string speakerNpcId, string listenerNpcId)
	{
		if (block.Type == AutonomyPlanBlockType.Work || IsDutyFirstNpc(speakerNpcId) || IsDutyFirstNpc(listenerNpcId))
		{
			return (toneAtStart == "warm") ? "practical_to_friendly" : "friendly_to_urgent";
		}
		if (pair.ActiveFlags.Contains("grudge", StringComparer.OrdinalIgnoreCase))
		{
			return (pair.FriendshipLikeValue() >= 35) ? "repair_or_escalate" : "escalating";
		}
		if (pair.Avoidance >= 40)
		{
			return "guarded";
		}
		switch (toneAtStart)
		{
		case "frustrated":
			return (pair.FriendshipLikeValue() >= 25) ? "repair_or_escalate" : "escalating";
		case "suspicious":
			return "digging_for_answers";
		case "excited":
			return "story_hook";
		case "tense":
			if (pair.FriendshipLikeValue() >= 20)
			{
				return "warming_up";
			}
			break;
		}
		if (toneAtStart == "warm" && pair.Tension >= 25)
		{
			return "cooling_off";
		}
		return "steady";
	}

	private static string ResolveExitReason(AutonomyPlanBlock block, string toneAtStart, string speakerNpcId, string listenerNpcId)
	{
		AutonomyPlanBlockType type = block.Type;
		bool flag = ((type == AutonomyPlanBlockType.Work || type == AutonomyPlanBlockType.Errand) ? true : false);
		if (flag || IsDutyFirstNpc(speakerNpcId) || IsDutyFirstNpc(listenerNpcId))
		{
			return "duty";
		}
		return toneAtStart switch
		{
			"frustrated" => "distance", 
			"awkward" => "awkwardness", 
			"tense" => "tension", 
			_ => "natural", 
		};
	}

	private static string ResolveArcOutcome(string toneAtStart, string purpose, int softCap)
	{
		if (toneAtStart == "warm" && purpose == "visit" && softCap >= 5)
		{
			return "warm_long_talk";
		}
		if (toneAtStart == "excited")
		{
			return "story_hook";
		}
		if (toneAtStart == "suspicious" || purpose == "rumor_check")
		{
			return "mystery_hook";
		}
		bool flag = toneAtStart == "frustrated";
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3;
			switch (purpose)
			{
			case "grievance":
			case "guarded_check_in":
			case "work_strain":
				flag3 = true;
				break;
			default:
				flag3 = false;
				break;
			}
			flag2 = flag3;
		}
		if (flag2)
		{
			return "friction_left_hanging";
		}
		if (purpose == "gossip" || purpose == "gossip_visit")
		{
			return "rumor_shared";
		}
		if (toneAtStart == "tense")
		{
			return "unresolved_tension";
		}
		if (toneAtStart == "awkward")
		{
			return "awkward_but_polite";
		}
		return "friendly";
	}

	private static ConversationAgeClass ResolveAgeClass(string? npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return ConversationAgeClass.Adult;
		}
		if (ChildNpcNames.Contains(npcName))
		{
			return ConversationAgeClass.Child;
		}
		if (YoungNpcNames.Contains(npcName))
		{
			return ConversationAgeClass.Young;
		}
		if (ElderNpcNames.Contains(npcName))
		{
			return ConversationAgeClass.Elder;
		}
		return ConversationAgeClass.Adult;
	}

	private static bool IsDutyFirstNpc(string? npcName)
	{
		switch (npcName)
		{
		case "Pierre":
		case "Morris":
		case "Gus":
		case "Robin":
		case "Clint":
		case "Harvey":
		case "Lewis":
			return true;
		default:
			return false;
		}
	}

	private static int GetAxis(NpcPairEmotionEntry pair, string axis)
	{
		int value;
		return pair.EmotionAxes.TryGetValue(axis, out value) ? value : 0;
	}

	private static int ConvertTimeToMinutes(int timeOfDay)
	{
		int num = timeOfDay / 100;
		int num2 = timeOfDay % 100;
		return num * 60 + num2;
	}
}
