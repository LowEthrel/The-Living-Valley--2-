using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.State;

public sealed class TopologyNode
{
	public string LocationId { get; init; } = string.Empty;

	public string Category { get; init; } = "public";

	public string? OwnerNpcId { get; init; }

	public string[] HouseholdNpcIds { get; init; } = Array.Empty<string>();

	public Point DefaultTile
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

	public bool IsInterior { get; init; }
}
