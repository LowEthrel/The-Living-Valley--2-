using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.State;

public sealed class AutonomyPlanBlock
{
	public string BlockId { get; set; } = string.Empty;

	public AutonomyPlanBlockType Type { get; set; } = AutonomyPlanBlockType.Rest;

	public string DutyRoleId { get; set; } = string.Empty;

	public string TargetNpcId { get; set; } = string.Empty;

	public string TargetLocation { get; set; } = string.Empty;

	public string TargetZoneId { get; set; } = string.Empty;

	public string TargetSpotRole { get; set; } = string.Empty;

	public string TargetSpotId { get; set; } = string.Empty;

	public string Reason { get; set; } = string.Empty;

	public int StartTime { get; set; }

	public int EndTime { get; set; }

	public AutonomyPlanBlockStatus Status { get; set; } = AutonomyPlanBlockStatus.Pending;

	public CompiledRoute? Route { get; set; }

	public Point TargetTile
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

	public bool RequiresExactTile { get; set; }

	public int EstimatedArrivalTime { get; set; }

	public int MaxWaitMinutes { get; set; } = 30;

	public string? FailureReason { get; set; }
}
