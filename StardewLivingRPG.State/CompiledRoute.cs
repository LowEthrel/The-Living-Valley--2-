using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.State;

public sealed class CompiledRoute
{
	public string SourceLocationId { get; init; } = string.Empty;

	public string DestinationLocationId { get; init; } = string.Empty;

	public List<RouteSegment> Segments { get; init; } = new List<RouteSegment>();

	public int TotalEstimatedMinutes { get; init; }

	public Point FinalArrivalTile
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		init
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}
}
