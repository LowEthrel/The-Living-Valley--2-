using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.Systems;

public sealed class NpcLocationSpot
{
	public string SpotId { get; init; } = string.Empty;

	public string LocationId { get; init; } = string.Empty;

	public string ZoneId { get; init; } = string.Empty;

	public string SpotRole { get; init; } = string.Empty;

	public Point PreferredTile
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

	public string[] AllowedNpcIds { get; init; } = Array.Empty<string>();

	public int Priority { get; init; }
}
