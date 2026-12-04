using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.Systems;

public sealed class FarmhandAnimalTaskTarget
{
	public Vector2 Tile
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

	public string TargetId { get; init; } = string.Empty;

	public string TargetLocationName { get; init; } = string.Empty;

	public bool RequiresInteriorVisit { get; init; }
}
