using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.State;

public sealed class AutonomyRuntimeState
{
	public string NpcId { get; set; } = string.Empty;

	public NpcDailyPlan? ActivePlan { get; set; }

	public int ActiveBlockIndex { get; set; } = -1;

	public string CurrentTargetNpcId { get; set; } = string.Empty;

	public string CurrentTargetLocation { get; set; } = string.Empty;

	public AutonomyOverrideStatus OverrideStatus { get; set; } = AutonomyOverrideStatus.Idle;

	public int RetryCount { get; set; }

	public int ReplanCount { get; set; }

	public int CompletedBlocksToday { get; set; }

	public int FailedBlocksToday { get; set; }

	public DateTime LastProgressUtc { get; set; }

	public DateTime NextEncounterAllowedUtc { get; set; }

	public int ActiveRouteSegmentIndex { get; set; } = -1;

	public List<Point> CurrentSegmentPath { get; set; } = new List<Point>();

	public Point CurrentSegmentTargetTile
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public Point LastKnownTile
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public Point PreviousKnownTile
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public int StationaryTicks { get; set; }

	public int OscillationTicks { get; set; }

	public bool NeedsLocalRepath { get; set; }

	public string StuckReason { get; set; } = string.Empty;

	public string ExpectedLocationId { get; set; } = string.Empty;

	public Point ExpectedTile
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public int ExpectedArrivalTime { get; set; }

	public int OffscreenProgressMinutes { get; set; }

	public string MovementPhase { get; set; } = "idle";

	public string? ActiveEncounterId { get; set; }

	public string? EncounterLockedPartnerNpcId { get; set; }

	public string? StagingTargetNpcId { get; set; }

	public int EncountersToday { get; set; }

	public string? LastEncounterPartnerNpcId { get; set; }

	public string? LastEncounterSummary { get; set; }

	public string? LastEncounterTopicTag { get; set; }

	public string? LastEncounterClosingLine { get; set; }

	public bool LastEncounterClosedWithGoodbye { get; set; }

	public DateTime LastEncounterEndedUtc { get; set; }

	public DateTime SamePairEncounterBlockedUntilUtc { get; set; }
}
