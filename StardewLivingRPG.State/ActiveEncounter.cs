using System;

namespace StardewLivingRPG.State;

public sealed class ActiveEncounter
{
	public string EncounterId { get; init; } = string.Empty;

	public string NpcA { get; init; } = string.Empty;

	public string NpcB { get; init; } = string.Empty;

	public string LocationId { get; init; } = string.Empty;

	public EncounterSource Source { get; init; }

	public float Score { get; init; }

	public string SelectedBeat { get; init; } = string.Empty;

	public int TurnDepth { get; init; }

	public EncounterPhase Phase { get; set; } = EncounterPhase.Pending;

	public int TurnsCompleted { get; set; }

	public ConversationPhase ConversationPhase { get; set; } = ConversationPhase.Approach;

	public string ExitInitiatorNpcId { get; set; } = string.Empty;

	public string ExitReason { get; set; } = string.Empty;

	public string ArcOutcome { get; set; } = string.Empty;

	public int MinimumTurnExchanges { get; set; } = 2;

	public bool HasMeaningfulOpening { get; set; }

	public bool HasGoodbyeExchange { get; set; }

	public string CurrentTopicTag { get; set; } = string.Empty;

	public string CurrentTone { get; set; } = string.Empty;

	public float CurrentMomentum { get; set; }

	public int ContinueDesireA { get; set; }

	public int ContinueDesireB { get; set; }

	public int LeavePressureA { get; set; }

	public int LeavePressureB { get; set; }

	public string LastSpeakerNpcId { get; set; } = string.Empty;

	public string LastMoveType { get; set; } = string.Empty;

	public string LastLineSummary { get; set; } = string.Empty;

	public int TurnBudgetSoftCap { get; set; } = 4;

	public bool HasMutualEngagement { get; set; }

	public bool HasExitStarted { get; set; }

	public bool ClosingComplete { get; set; }

	public AutonomyPlanBlockType BlockTypeContext { get; set; } = AutonomyPlanBlockType.Socialize;

	public int BlockEndTime { get; set; }

	public ConversationScenario? Scenario { get; set; }

	public DateTime StartedUtc { get; init; }

	public DateTime? CompletedUtc { get; set; }
}
