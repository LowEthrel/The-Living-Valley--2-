using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;
using StardewValley;
using xTile;
using xTile.Layers;

namespace StardewLivingRPG.Systems;

public sealed class NpcAutonomyExecutionService
{
	private readonly ModConfig _config;

	private readonly NpcWalkabilityService _walkabilityService;

	private readonly Dictionary<string, int> _stuckTickCountByNpcId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public NpcAutonomyExecutionService(ModConfig config, NpcWalkabilityService walkabilityService)
	{
		_config = config;
		_walkabilityService = walkabilityService;
	}

	public MovementTickResult Tick(NPC? npc, AutonomyRuntimeState runtime, AutonomyPlanBlock activeBlock, int gameTimeOfDay)
	{
		AutonomyPlanBlockType type = activeBlock.Type;
		if ((type == AutonomyPlanBlockType.BaseAnchor || type == AutonomyPlanBlockType.RequiredDuty) ? true : false)
		{
			runtime.MovementPhase = "vanilla_driving";
			return MovementTickResult.InProgress;
		}
		if (Game1.eventUp)
		{
			runtime.MovementPhase = "hard_lock_yield";
			return MovementTickResult.HardLockYield;
		}
		if (npc != null && ((Character)npc).currentLocation != null)
		{
			return TickLoadedNpc(npc, runtime, activeBlock);
		}
		return TickUnloadedNpc(runtime, activeBlock);
	}

	public bool TryResolveFallbackTile(GameLocation location, NPC npc, AutonomyPlanBlock block)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		if (location == null || block.TargetTile != Point.Zero)
		{
			return block.TargetTile != Point.Zero;
		}
		Point preferredTile = FindWarpEntryOrMapCenter(location);
		if (_walkabilityService.TryFindNearestWalkableTile(location, preferredTile, 8, (Character?)(object)npc, out var safeTile))
		{
			block.TargetTile = safeTile;
			return true;
		}
		return false;
	}

	private static Point FindWarpEntryOrMapCenter(GameLocation location)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		if (((NetList<Warp, NetRef<Warp>>)(object)location.warps).Count > 0)
		{
			Warp val = ((NetList<Warp, NetRef<Warp>>)(object)location.warps)[0];
			return new Point(val.X, Math.Max(0, val.Y - 1));
		}
		Map map = location.Map;
		Layer val2 = ((map != null) ? map.GetLayer("Back") : null);
		if (val2 != null)
		{
			int num = val2.LayerWidth / 2;
			int num2 = val2.LayerHeight / 2;
			for (int i = 0; i <= Math.Max(val2.LayerWidth, val2.LayerHeight); i++)
			{
				for (int j = -i; j <= i; j++)
				{
					for (int k = -i; k <= i; k++)
					{
						if (Math.Abs(j) == i || Math.Abs(k) == i || i <= 0)
						{
							int num3 = num + j;
							int num4 = num2 + k;
							if (num3 >= 0 && num4 >= 0 && num3 < val2.LayerWidth && num4 < val2.LayerHeight && val2.Tiles[num3, num4] != null)
							{
								return new Point(num3, num4);
							}
						}
					}
				}
			}
		}
		return new Point(10, 10);
	}

	public bool HasArrived(NPC? npc, AutonomyRuntimeState runtime, AutonomyPlanBlock activeBlock)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		if (npc != null && ((Character)npc).currentLocation != null && string.Equals(((Character)npc).currentLocation.Name, activeBlock.TargetLocation, StringComparison.OrdinalIgnoreCase))
		{
			if (activeBlock.TargetTile == Point.Zero)
			{
				if (TryResolveFallbackTile(((Character)npc).currentLocation, npc, activeBlock))
				{
					return Vector2.Distance(((Character)npc).Tile, new Vector2((float)activeBlock.TargetTile.X, (float)activeBlock.TargetTile.Y)) <= 1.25f;
				}
				if (!activeBlock.RequiresExactTile)
				{
					return true;
				}
				return false;
			}
			float num = Vector2.Distance(((Character)npc).Tile, new Vector2((float)activeBlock.TargetTile.X, (float)activeBlock.TargetTile.Y));
			if (num <= 1.25f)
			{
				return true;
			}
		}
		if (string.Equals(runtime.ExpectedLocationId, activeBlock.TargetLocation, StringComparison.OrdinalIgnoreCase) && runtime.OffscreenProgressMinutes >= (activeBlock.Route?.TotalEstimatedMinutes ?? 0))
		{
			if (activeBlock.RequiresExactTile && activeBlock.TargetTile == Point.Zero)
			{
				return false;
			}
			return true;
		}
		return false;
	}

	public void WarpNpcTo(NPC npc, string locationId, Point tile)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		if (npc == null || string.IsNullOrWhiteSpace(locationId))
		{
			return;
		}
		GameLocation locationFromName = Game1.getLocationFromName(locationId);
		if (locationFromName != null && !_walkabilityService.IsTileWalkable(locationFromName, tile, (Character?)(object)npc))
		{
			if (_walkabilityService.TryFindNearestWalkableTile(locationFromName, tile, 16, (Character?)(object)npc, out var safeTile))
			{
				tile = safeTile;
			}
			else
			{
				Point preferredTile = FindWarpEntryOrMapCenter(locationFromName);
				if (_walkabilityService.TryFindNearestWalkableTile(locationFromName, preferredTile, 16, (Character?)(object)npc, out var safeTile2))
				{
					tile = safeTile2;
				}
			}
		}
		((Character)npc).controller = null;
		((Character)npc).Halt();
		Game1.warpCharacter(npc, locationId, new Vector2((float)tile.X, (float)tile.Y));
	}

	public void ResetStuckTracking(string npcId)
	{
		_stuckTickCountByNpcId.Remove(npcId);
	}

	private MovementTickResult TickLoadedNpc(NPC npc, AutonomyRuntimeState runtime, AutonomyPlanBlock activeBlock)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		GameLocation currentLocation = ((Character)npc).currentLocation;
		if (currentLocation == null)
		{
			return MovementTickResult.WaitingForLoad;
		}
		runtime.MovementPhase = "vanilla_schedule";
		runtime.ExpectedLocationId = currentLocation.Name ?? runtime.ExpectedLocationId;
		runtime.ExpectedTile = new Point((int)((Character)npc).Tile.X, (int)((Character)npc).Tile.Y);
		if (HasArrived(npc, runtime, activeBlock))
		{
			runtime.MovementPhase = "arrived";
			runtime.CurrentSegmentTargetTile = Point.Zero;
			runtime.CurrentSegmentPath.Clear();
			runtime.NeedsLocalRepath = false;
			runtime.StationaryTicks = 0;
			runtime.OscillationTicks = 0;
			ResetStuckTracking(runtime.NpcId);
			return MovementTickResult.Arrived;
		}
		return MovementTickResult.InProgress;
	}

	private MovementTickResult TickUnloadedNpc(AutonomyRuntimeState runtime, AutonomyPlanBlock activeBlock)
	{
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		runtime.MovementPhase = "offscreen";
		CompiledRoute route = activeBlock.Route;
		if (route == null)
		{
			return MovementTickResult.InProgress;
		}
		runtime.OffscreenProgressMinutes++;
		int num = 0;
		foreach (RouteSegment segment in route.Segments)
		{
			num += segment.EstimatedMinutes;
			if (runtime.OffscreenProgressMinutes < num)
			{
				runtime.ExpectedLocationId = segment.FromLocationId;
				runtime.ExpectedTile = segment.DepartureTile;
				break;
			}
			runtime.ExpectedLocationId = segment.ToLocationId;
			runtime.ExpectedTile = segment.ArrivalTile;
			segment.Status = RouteSegmentStatus.Completed;
		}
		if (runtime.OffscreenProgressMinutes >= route.TotalEstimatedMinutes)
		{
			runtime.ExpectedLocationId = route.DestinationLocationId;
			runtime.ExpectedTile = ((activeBlock.TargetTile != Point.Zero) ? activeBlock.TargetTile : route.FinalArrivalTile);
			runtime.MovementPhase = "arrived";
			return MovementTickResult.Arrived;
		}
		return MovementTickResult.WaitingForLoad;
	}
}
