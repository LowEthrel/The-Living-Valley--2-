using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.State;

public sealed class TopologyEdge
{
	public string FromLocationId { get; init; } = string.Empty;

	public string ToLocationId { get; init; } = string.Empty;

	public Point WarpFromTile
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

	public Point WarpToTile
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

	public int EstimatedTravelMinutes { get; init; } = 5;

	public bool IsWarp { get; init; }

	public bool IsDoor { get; init; }
}
