using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Netcode;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Network;
using StardewValley.Objects;
using StardewValley.Pathfinding;
using StardewValley.TerrainFeatures;
using xTile;
using xTile.Dimensions;
using xTile.Layers;
using xTile.ObjectModel;
using xTile.Tiles;

namespace StardewLivingRPG.Systems;

public sealed class NpcWalkabilityService
{
	private const int TileSize = 64;

	public bool IsTileWalkable(GameLocation? location, Point tile, Character? actor = null)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		string blockerDescription;
		return IsTileWalkableCore(location, tile, actor, ignoreTransientOccupants: false, out blockerDescription);
	}

	public bool IsTileStructurallyWalkable(GameLocation? location, Point tile, Character? actor = null)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		string blockerDescription;
		return IsTileWalkableCore(location, tile, actor, ignoreTransientOccupants: true, out blockerDescription);
	}

	public bool IsTileStructurallyWalkable(GameLocation? location, Point tile, Character? actor, out string? blockerDescription)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return IsTileWalkableCore(location, tile, actor, ignoreTransientOccupants: true, out blockerDescription);
	}

	private static bool IsTileWalkableCore(GameLocation? location, Point tile, Character? actor, bool ignoreTransientOccupants, out string? blockerDescription)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0393: Unknown result type (might be due to invalid IL or missing references)
		//IL_041f: Unknown result type (might be due to invalid IL or missing references)
		//IL_043c: Unknown result type (might be due to invalid IL or missing references)
		blockerDescription = null;
		if (location == null || location.Map == null)
		{
			blockerDescription = "missing_location";
			return false;
		}
		if (tile.X < 0 || tile.Y < 0)
		{
			blockerDescription = "out_of_bounds";
			return false;
		}
		Layer val = ((location.Map.Layers.Count > 0) ? location.Map.Layers[0] : null);
		if (val == null || tile.X >= val.LayerWidth || tile.Y >= val.LayerHeight)
		{
			blockerDescription = "out_of_bounds";
			return false;
		}
		Layer layer = location.Map.GetLayer("Back");
		if (((layer != null) ? layer.Tiles[tile.X, tile.Y] : null) == null)
		{
			blockerDescription = "void_tile";
			return false;
		}
		if (HasImpassableBuildingsTile(location, tile))
		{
			blockerDescription = "buildings_layer";
			return false;
		}
		Vector2 val2 = new Vector2((float)tile.X, (float)tile.Y);
		Location val3 = new Location(tile.X * 64, tile.Y * 64);
		Rectangle val4 = new Rectangle(0, 0, 64, 64);
		if (!location.isTilePassable(val3, val4))
		{
			blockerDescription = "tile_passability";
			return false;
		}
		if (HasNoPathProperty(location, tile))
		{
			blockerDescription = "no_path_property";
			return false;
		}
		Rectangle val5 = BuildCollisionRect(tile);
		if (IsBlockedByCollision(location, val5, actor, ignoreTransientOccupants))
		{
			blockerDescription = "collision";
			return false;
		}
		Object val6 = default;
		if (location.Objects.TryGetValue(val2, ref val6) && val6 != null)
		{
			Object val7 = val6;
			if (!val7.isPassable())
			{
				blockerDescription = "object";
				return false;
			}
		}
		TerrainFeature val8 = default;
		if (((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)location.terrainFeatures).TryGetValue(val2, ref val8) && val8 != null)
		{
			TerrainFeature val9 = val8;
			if (!val9.isPassable(actor))
			{
				blockerDescription = "terrain_feature";
				return false;
			}
		}
		Rectangle boundingBox;
		foreach (LargeTerrainFeature largeTerrainFeature in location.largeTerrainFeatures)
		{
			boundingBox = ((TerrainFeature)largeTerrainFeature).getBoundingBox();
			if (boundingBox.Intersects(val5))
			{
				blockerDescription = "large_terrain_feature";
				return false;
			}
		}
		foreach (ResourceClump resourceClump in location.resourceClumps)
		{
			if (resourceClump.occupiesTile(tile.X, tile.Y))
			{
				blockerDescription = "resource_clump";
				return false;
			}
		}
		foreach (Furniture item in location.furniture)
		{
			if (item != null)
			{
				Furniture val10 = item;
				boundingBox = ((Object)val10).GetBoundingBox();
				if (boundingBox.Intersects(val5))
				{
					blockerDescription = "furniture";
					return false;
				}
			}
		}
		if (!ignoreTransientOccupants && ((IEnumerable<NPC>)location.characters).Any((NPC character) =>
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			return character != null && (object)character != actor && (int)((Character)character).Tile.X == tile.X && (int)((Character)character).Tile.Y == tile.Y;
		}))
		{
			blockerDescription = "npc_occupant";
			return false;
		}
		if (!ignoreTransientOccupants && Game1.player != null && (object)Game1.player != actor && (int)((Character)Game1.player).Tile.X == tile.X && (int)((Character)Game1.player).Tile.Y == tile.Y)
		{
			blockerDescription = "player_occupant";
			return false;
		}
		foreach (Building building in location.buildings)
		{
			if (building != null)
			{
				int value = ((NetFieldBase<int, NetInt>)(object)building.tileX).Value;
				int value2 = ((NetFieldBase<int, NetInt>)(object)building.tileY).Value;
				int value3 = ((NetFieldBase<int, NetInt>)(object)building.tilesWide).Value;
				int value4 = ((NetFieldBase<int, NetInt>)(object)building.tilesHigh).Value;
				if (tile.X >= value && tile.X < value + value3 && tile.Y >= value2 && tile.Y < value2 + value4)
				{
					blockerDescription = "building_footprint";
					return false;
				}
			}
		}
		return true;
	}

	public bool IsTileStageable(GameLocation? location, Point tile)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0352: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0369: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		if (location == null || location.Map == null)
		{
			return false;
		}
		if (tile.X < 0 || tile.Y < 0)
		{
			return false;
		}
		Layer val = ((location.Map.Layers.Count > 0) ? location.Map.Layers[0] : null);
		if (val == null || tile.X >= val.LayerWidth || tile.Y >= val.LayerHeight)
		{
			return false;
		}
		Layer layer = location.Map.GetLayer("Back");
		if (((layer != null) ? layer.Tiles[tile.X, tile.Y] : null) == null)
		{
			return false;
		}
		if (HasImpassableBuildingsTile(location, tile))
		{
			return false;
		}
		Location val2 = new Location(tile.X * 64, tile.Y * 64);
		Rectangle val3 = new Rectangle(0, 0, 64, 64);
		if (!location.isTilePassable(val2, val3))
		{
			return false;
		}
		if (HasNoPathProperty(location, tile))
		{
			return false;
		}
		Rectangle val4 = BuildCollisionRect(tile);
		if (IsBlockedByCollision(location, val4, null, ignoreTransientOccupants: true))
		{
			return false;
		}
		Vector2 val5 = new Vector2((float)tile.X, (float)tile.Y);
		Object val6 = default;
		if (location.Objects.TryGetValue(val5, ref val6) && val6 != null)
		{
			Object val7 = val6;
			if (!val7.isPassable())
			{
				return false;
			}
		}
		TerrainFeature val8 = default;
		if (((NetDictionary<Vector2, TerrainFeature, NetRef<TerrainFeature>, SerializableDictionary<Vector2, TerrainFeature>, NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>>>)(object)location.terrainFeatures).TryGetValue(val5, ref val8) && val8 != null)
		{
			TerrainFeature val9 = val8;
			if (!val9.isPassable((Character)null))
			{
				return false;
			}
		}
		Rectangle boundingBox;
		foreach (LargeTerrainFeature largeTerrainFeature in location.largeTerrainFeatures)
		{
			boundingBox = ((TerrainFeature)largeTerrainFeature).getBoundingBox();
			if (boundingBox.Intersects(val4))
			{
				return false;
			}
		}
		foreach (ResourceClump resourceClump in location.resourceClumps)
		{
			if (resourceClump.occupiesTile(tile.X, tile.Y))
			{
				return false;
			}
		}
		foreach (Furniture item in location.furniture)
		{
			if (item != null)
			{
				Furniture val10 = item;
				boundingBox = ((Object)val10).GetBoundingBox();
				if (boundingBox.Intersects(val4))
				{
					return false;
				}
			}
		}
		foreach (Building building in location.buildings)
		{
			if (building != null)
			{
				int value = ((NetFieldBase<int, NetInt>)(object)building.tileX).Value;
				int value2 = ((NetFieldBase<int, NetInt>)(object)building.tileY).Value;
				int value3 = ((NetFieldBase<int, NetInt>)(object)building.tilesWide).Value;
				int value4 = ((NetFieldBase<int, NetInt>)(object)building.tilesHigh).Value;
				if (tile.X >= value && tile.X < value + value3 && tile.Y >= value2 && tile.Y < value2 + value4)
				{
					return false;
				}
			}
		}
		return true;
	}

	public bool IsNearWarpTile(GameLocation? location, Point tile, int radius = 0)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return location != null && ((IEnumerable<Warp>)location.warps).Any((Warp warp) => Math.Abs(warp.X - tile.X) <= radius && Math.Abs(warp.Y - tile.Y) <= radius);
	}

	public bool IsNearEntranceTile(GameLocation? location, Point tile, int radius = 0)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		if (location == null)
		{
			return false;
		}
		if (((IEnumerable<Warp>)location.warps).Any((Warp warp) => Math.Abs(warp.X - tile.X) <= radius && Math.Abs(warp.Y - tile.Y) <= radius))
		{
			return true;
		}
		if (!(((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)location.doors)?.Pairs).HasValue)
		{
			return false;
		}
		Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)location.doors).Pairs.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<Point, string> current = enumerator.Current;
				if (Math.Abs(current.Key.X - tile.X) <= radius && Math.Abs(current.Key.Y - tile.Y) <= radius)
				{
					return true;
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return false;
	}

	public bool IsNpcOverlappingAnyNpc(NPC? npc, GameLocation? location = null)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		if (npc == null)
		{
			return false;
		}
		GameLocation val = location ?? ((Character)npc).currentLocation;
		if (val == null)
		{
			return false;
		}
		Rectangle boundingBox = ((Character)npc).GetBoundingBox();
		foreach (NPC character in val.characters)
		{
			if (character != null && character != npc)
			{
				Rectangle boundingBox2 = ((Character)character).GetBoundingBox();
				if (boundingBox2.Intersects(boundingBox))
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool TryFindNearestWalkableTile(GameLocation? location, Point preferredTile, int maxRadius, Character? actor, out Point safeTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		return TryFindNearestTile(location, preferredTile, maxRadius, actor, useStructuralWalkability: false, out safeTile);
	}

	public bool TryFindNearestStructurallyWalkableTile(GameLocation? location, Point preferredTile, int maxRadius, Character? actor, out Point safeTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		return TryFindNearestTile(location, preferredTile, maxRadius, actor, useStructuralWalkability: true, out safeTile);
	}

	private bool TryFindNearestTile(GameLocation? location, Point preferredTile, int maxRadius, Character? actor, bool useStructuralWalkability, out Point safeTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		safeTile = Point.Zero;
		if (location == null)
		{
			return false;
		}
		if (IsTileWalkableForSearch(location, preferredTile, actor, useStructuralWalkability))
		{
			safeTile = preferredTile;
			return true;
		}
		for (int i = 1; i <= maxRadius; i++)
		{
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					if (Math.Abs(j) == i || Math.Abs(k) == i)
					{
						Point val = new Point(preferredTile.X + j, preferredTile.Y + k);
						if (IsTileWalkableForSearch(location, val, actor, useStructuralWalkability))
						{
							safeTile = val;
							return true;
						}
					}
				}
			}
		}
		return false;
	}

	private bool IsTileWalkableForSearch(GameLocation location, Point tile, Character? actor, bool useStructuralWalkability)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		return useStructuralWalkability ? IsTileStructurallyWalkable(location, tile, actor) : IsTileWalkable(location, tile, actor);
	}

	private static Rectangle BuildCollisionRect(Point tile)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		return new Rectangle(tile.X * 64 + 8, tile.Y * 64 + 16, 48, 40);
	}

	private static bool IsBlockedByCollision(GameLocation location, Rectangle collisionRect, Character? actor, bool ignoreTransientOccupants)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (!location.isCollidingPosition(collisionRect, Game1.viewport, actor))
		{
			return false;
		}
		if (!ignoreTransientOccupants)
		{
			return true;
		}
		return !IsCollisionOnlyTransientOccupant(location, collisionRect, actor);
	}

	private static bool IsCollisionOnlyTransientOccupant(GameLocation location, Rectangle collisionRect, Character? actor)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		if (((IEnumerable<NPC>)location.characters).Any((NPC character) =>
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			int result2;
			if (character != null && (object)character != actor)
			{
				Rectangle boundingBox2 = ((Character)character).GetBoundingBox();
				result2 = (boundingBox2.Intersects(collisionRect) ? 1 : 0);
			}
			else
			{
				result2 = 0;
			}
			return (byte)result2 != 0;
		}))
		{
			return true;
		}
		int result;
		if (Game1.player != null && (object)Game1.player != actor)
		{
			Rectangle boundingBox = ((Character)Game1.player).GetBoundingBox();
			result = (boundingBox.Intersects(collisionRect) ? 1 : 0);
		}
		else
		{
			result = 0;
		}
		return (byte)result != 0;
	}

	private static bool HasNoPathProperty(GameLocation location, Point tile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		return HasBlockingProperty(location, tile, "Back") || HasBlockingProperty(location, tile, "Buildings") || HasBlockingProperty(location, tile, "Front");
	}

	private static bool HasBlockingProperty(GameLocation location, Point tile, string layerName)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		return !string.IsNullOrWhiteSpace(location.doesTileHaveProperty(tile.X, tile.Y, "NoPath", layerName, false)) || string.Equals(location.doesTileHaveProperty(tile.X, tile.Y, "NPCBarrier", layerName, false), "T", StringComparison.OrdinalIgnoreCase) || string.Equals(location.doesTileHaveProperty(tile.X, tile.Y, "TouchAction", layerName, false), "Door", StringComparison.OrdinalIgnoreCase);
	}

	private static bool HasImpassableBuildingsTile(GameLocation location, Point tile)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		Map map = location.Map;
		Layer val = ((map != null) ? map.GetLayer("Buildings") : null);
		if (val == null || tile.X < 0 || tile.Y < 0 || tile.X >= val.LayerWidth || tile.Y >= val.LayerHeight)
		{
			return false;
		}
		Tile val2 = val.Tiles[tile.X, tile.Y];
		bool flag = val2 != null && ((IDictionary<string, PropertyValue>)val2.TileIndexProperties).TryGetValue("Passable", out PropertyValue value) && string.Equals(((object)value)?.ToString(), "T", StringComparison.OrdinalIgnoreCase);
		return val2 != null && !flag && !string.Equals(location.doesTileHaveProperty(tile.X, tile.Y, "Passable", "Buildings", false), "T", StringComparison.OrdinalIgnoreCase);
	}

	public bool HasLineOfSight(GameLocation? location, Point tileA, Point tileB)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		if (((location != null) ? location.Map : null) == null)
		{
			return false;
		}
		Layer layer = location.Map.GetLayer("Buildings");
		if (layer == null)
		{
			return true;
		}
		int num = tileA.X;
		int num2 = tileA.Y;
		int x = tileB.X;
		int y = tileB.Y;
		int num3 = Math.Abs(x - num);
		int num4 = Math.Abs(y - num2);
		int num5 = ((num < x) ? 1 : (-1));
		int num6 = ((num2 < y) ? 1 : (-1));
		int num7 = num3 - num4;
		while (true)
		{
			if ((num != tileA.X || num2 != tileA.Y) && (num != tileB.X || num2 != tileB.Y))
			{
				if (num < 0 || num2 < 0 || num >= layer.LayerWidth || num2 >= layer.LayerHeight)
				{
					return false;
				}
				if (IsSightBlockingTile(location, layer, num, num2))
				{
					return false;
				}
			}
			if (num == x && num2 == y)
			{
				break;
			}
			int num8 = 2 * num7;
			if (num8 > -num4)
			{
				num7 -= num4;
				num += num5;
			}
			if (num8 < num3)
			{
				num7 += num3;
				num2 += num6;
			}
		}
		return true;
	}

	private static bool IsSightBlockingTile(GameLocation location, Layer buildingsLayer, int x, int y)
	{
		if (buildingsLayer.Tiles[x, y] == null)
		{
			return false;
		}
		Layer layer = location.Map.GetLayer("Back");
		if (((layer != null) ? layer.Tiles[x, y] : null) == null)
		{
			return true;
		}
		int num = 1;
		int num2 = y - 1;
		while (num2 >= 0 && buildingsLayer.Tiles[x, num2] != null && num < 3)
		{
			num++;
			num2--;
		}
		for (int i = y + 1; i < buildingsLayer.LayerHeight && buildingsLayer.Tiles[x, i] != null; i++)
		{
			if (num >= 3)
			{
				break;
			}
			num++;
		}
		return num >= 3;
	}

	public bool IsNpcStageableWhereStanding(GameLocation? location, NPC npc)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		if (IsTileStageable(location, ((Character)npc).TilePoint))
		{
			return true;
		}
		if (location == null)
		{
			return false;
		}
		if (((Character)npc).TilePoint == npc.previousEndPoint)
		{
			return true;
		}
		SchedulePathDescription val = npc.Schedule?.Where((KeyValuePair<int, SchedulePathDescription> entry) => entry.Key <= Game1.timeOfDay).OrderByDescending((KeyValuePair<int, SchedulePathDescription> entry) => entry.Key).Select((KeyValuePair<int, SchedulePathDescription> entry) => entry.Value)
			.FirstOrDefault();
		return val != null && val.targetTile == ((Character)npc).TilePoint && string.Equals(val.targetLocationName, location.Name, StringComparison.OrdinalIgnoreCase);
	}
}
