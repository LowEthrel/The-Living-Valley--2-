using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Network;
using StardewValley.Pathfinding;
using xTile;
using xTile.Dimensions;
using xTile.Layers;

namespace StardewLivingRPG.Systems;

public sealed class FarmhandPathfinding
{
	private sealed class WarpGraphHop
	{
		public string FromLocationName { get; init; } = string.Empty;

		public Point WarpTile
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

		public Point NextEntryTile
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

	private const int MaxWarpGraphDepth = 8;

	private readonly IMonitor _monitor;

	private readonly NpcWalkabilityService _walkabilityService = new NpcWalkabilityService();

	private readonly Dictionary<string, bool> _ignoreScheduleBeforeDuty = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

	private static readonly ConcurrentDictionary<string, MemberInfo?> MemberLookupCache = new ConcurrentDictionary<string, MemberInfo>(StringComparer.Ordinal);

	private static readonly HashSet<string> InternalFarmWarpTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "FarmHouse", "Greenhouse", "Cellar", "FarmCave" };

	private static readonly string[] ScheduleLocationMemberCandidates = new string[8] { "targetLocationName", "TargetLocationName", "locationName", "LocationName", "location", "Location", "locationId", "LocationId" };

	private static readonly string[] ScheduleTileMemberCandidates = new string[8] { "endPoint", "EndPoint", "targetTile", "TargetTile", "tile", "Tile", "point", "Point" };

	private static readonly string[] ScheduleFacingMemberCandidates = new string[6] { "facingDirection", "FacingDirection", "facing", "Facing", "direction", "Direction" };

	public FarmhandPathfinding(IMonitor monitor)
	{
		_monitor = monitor;
	}

	public bool TryResolveFarmExitWarpTile(GameLocation farm, Point nearTile, out Point tile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		tile = Point.Zero;
		bool result = false;
		int num = int.MaxValue;
		Enumerator<Warp, NetRef<Warp>> enumerator = ((NetList<Warp, NetRef<Warp>>)(object)farm.warps).GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Warp current = enumerator.Current;
				if (current != null && string.Equals(current.TargetName, "BusStop", StringComparison.OrdinalIgnoreCase))
				{
					int num2 = Math.Abs(current.X - nearTile.X) + Math.Abs(current.Y - nearTile.Y);
					if (num2 < num)
					{
						num = num2;
						tile = new Point(current.X, current.Y);
						result = true;
					}
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return result;
	}

	public bool TryResolveFarmEntryTile(GameLocation farm, NPC npc, out Point tile)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		tile = Point.Zero;
		if (farm == null)
		{
			return false;
		}
		Enumerator<Warp, NetRef<Warp>> enumerator = ((NetList<Warp, NetRef<Warp>>)(object)farm.warps).GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Warp current = enumerator.Current;
				if (current == null || !string.Equals(current.TargetName, "BusStop", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				Point val = new Point(current.X, current.Y);
				int[] array = new int[2] { -1, 1 };
				foreach (int num in array)
				{
					Point val2 = new Point(current.X + num * 2, current.Y);
					if (IsLayerPassableForNpc(farm, val2))
					{
						tile = val2;
						return true;
					}
				}
				int[] array2 = new int[2] { -1, 1 };
				foreach (int num2 in array2)
				{
					Point val3 = new Point(current.X + num2, current.Y);
					if (IsLayerPassableForNpc(farm, val3))
					{
						tile = val3;
						return true;
					}
				}
				if (!_walkabilityService.TryFindNearestWalkableTile(farm, val, 4, (Character?)(object)npc, out var safeTile) || !(safeTile != val))
				{
					continue;
				}
				tile = safeTile;
				return true;
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		Point val4 = new Point(65, 15);
		if (_walkabilityService.IsTileWalkable(farm, val4, (Character?)(object)npc))
		{
			tile = val4;
			return true;
		}
		if (_walkabilityService.TryFindNearestWalkableTile(farm, val4, 8, (Character?)(object)npc, out var safeTile2))
		{
			tile = safeTile2;
			return true;
		}
		Point val5 = ((IEnumerable<Warp>)(from warp in (IEnumerable<Warp>)farm.warps
			where warp != null
			where IsExternalEdgeWarp(farm, warp)
			orderby GetEdgeDistance(farm, warp), warp.Y, warp.X
			select warp)).Select((Func<Warp, Point>)((Warp warp) =>
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return new Point(warp.X, warp.Y);
		})).FirstOrDefault((Point candidate) =>
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			return _walkabilityService.IsTileWalkable(farm, candidate, (Character?)(object)npc);
		});
		if (val5 != Point.Zero)
		{
			tile = val5;
			return true;
		}
		int num3 = 0;
		while (true)
		{
			int num4 = num3;
			Map map = farm.Map;
			if (num4 >= Math.Min((map != null) ? map.Layers[0].LayerHeight : 0, 20))
			{
				break;
			}
			int num5 = 0;
			while (true)
			{
				int num6 = num5;
				Map map2 = farm.Map;
				if (num6 >= ((map2 != null) ? map2.Layers[0].LayerWidth : 0))
				{
					break;
				}
				Point val6 = new Point(num5, num3);
				if (_walkabilityService.IsTileWalkable(farm, val6, (Character?)(object)npc))
				{
					tile = val6;
					return true;
				}
				num5++;
			}
			num3++;
		}
		tile = new Point(65, 15);
		return true;
	}

	private static bool IsLayerPassableForNpc(GameLocation location, Point tile)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		Map map = location.Map;
		ReadOnlyCollection<Layer> readOnlyCollection = ((map != null) ? map.Layers : null);
		if (readOnlyCollection == null || readOnlyCollection.Count <= 0)
		{
			return false;
		}
		Layer val = readOnlyCollection[0];
		if (tile.X < 0 || tile.Y < 0 || tile.X >= val.LayerWidth || tile.Y >= val.LayerHeight)
		{
			return false;
		}
		return location.isTilePassable(new Location(tile.X * 64, tile.Y * 64), new Rectangle(0, 0, 64, 64));
	}

	public bool TryResolveApproachTile(GameLocation location, Point targetTile, NPC npc, out Point approachTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		approachTile = targetTile;
		if (_walkabilityService.IsTileWalkable(location, targetTile, (Character?)(object)npc))
		{
			return true;
		}
		for (int i = 1; i <= 2; i++)
		{
			foreach (Point item in EnumerateOffsets(i))
			{
				Point val = new Point(targetTile.X + item.X, targetTile.Y + item.Y);
				if (_walkabilityService.IsTileWalkable(location, val, (Character?)(object)npc))
				{
					approachTile = val;
					return true;
				}
			}
		}
		return false;
	}

	public bool TryResolveLocationTransition(GameLocation fromLocation, string targetLocationName, NPC npc, out Point fromTile, out Point toTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		fromTile = Point.Zero;
		toTile = Point.Zero;
		if (fromLocation == null || npc == null || string.IsNullOrWhiteSpace(targetLocationName))
		{
			return false;
		}
		GameLocation val = ResolveLocationByIdentity(targetLocationName);
		if (val == null)
		{
			return false;
		}
		Farm val2 = (Farm)(object)((fromLocation is Farm) ? fromLocation : null);
		if (val2 != null && TryResolveBuildingDoorTransition(val2, val, npc, out fromTile, out toTile))
		{
			return true;
		}
		Enumerator<Warp, NetRef<Warp>> enumerator = ((NetList<Warp, NetRef<Warp>>)(object)fromLocation.warps).GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Warp current = enumerator.Current;
				if (!MatchesLocationIdentity(current.TargetName, val) || !TryFinalizeTransitionTiles(fromLocation, val, npc, new Point(current.X, current.Y), new Point(current.TargetX, current.TargetY), out fromTile, out toTile))
				{
					continue;
				}
				return true;
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		if ((((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)fromLocation.doors)?.Pairs).HasValue)
		{
			Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator2 = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)fromLocation.doors).Pairs.GetEnumerator();
			try
			{
				while (enumerator2.MoveNext())
				{
					KeyValuePair<Point, string> current2 = enumerator2.Current;
					if (MatchesLocationIdentity(current2.Value, val))
					{
						Point val3 = ResolveDoorArrivalTile(val, fromLocation);
						if (val3 == Point.Zero)
						{
							val3 = new Point(current2.Key.X, current2.Key.Y);
						}
						if (TryFinalizeTransitionTiles(fromLocation, val, npc, new Point(current2.Key.X, current2.Key.Y), val3, out fromTile, out toTile))
						{
							return true;
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
			}
		}
		return false;
	}

	private bool TryResolveBuildingDoorTransition(Farm farm, GameLocation targetLocation, NPC npc, out Point fromTile, out Point toTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		fromTile = Point.Zero;
		toTile = Point.Zero;
		foreach (Building building in ((GameLocation)farm).buildings)
		{
			if (building == null)
			{
				continue;
			}
			GameLocation value = ((NetFieldBase<GameLocation, NetRef<GameLocation>>)(object)building.indoors).Value;
			if (value == null || !MatchesLocationIdentity(value.NameOrUniqueName, targetLocation))
			{
				continue;
			}
			Point val = ResolveDoorArrivalTile(targetLocation, (GameLocation)(object)farm);
			if (!(val == Point.Zero))
			{
				Point rawFromTile = new Point(((NetFieldBase<int, NetInt>)(object)building.tileX).Value + building.humanDoor.X, ((NetFieldBase<int, NetInt>)(object)building.tileY).Value + building.humanDoor.Y);
				if (TryFinalizeTransitionTiles((GameLocation)(object)farm, targetLocation, npc, rawFromTile, val, out fromTile, out toTile))
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool TryResolveLocationIdentity(string locationIdentity, out GameLocation? location)
	{
		location = ResolveLocationByIdentity(locationIdentity);
		return location != null;
	}

	public bool TryPlanWarpGraphRoute(string startLocationName, GameLocation destination, Point destinationTile, out List<CommuteWalkLeg> legs)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		legs = new List<CommuteWalkLeg>();
		if (string.IsNullOrWhiteSpace(startLocationName) || destination == null)
		{
			return false;
		}
		if (MatchesLocationIdentity(startLocationName, destination))
		{
			legs.Add(new CommuteWalkLeg
			{
				LocationName = (destination.NameOrUniqueName ?? destination.Name),
				TargetTile = destinationTile
			});
			return true;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { startLocationName };
		Dictionary<string, WarpGraphHop> dictionary = new Dictionary<string, WarpGraphHop>(StringComparer.OrdinalIgnoreCase);
		Queue<(string, int)> queue = new Queue<(string, int)>();
		queue.Enqueue((startLocationName, 0));
		while (queue.Count > 0)
		{
			var (text, num) = queue.Dequeue();
			if (num >= 8)
			{
				continue;
			}
			GameLocation val = ResolveLocationByIdentity(text);
			if (val == null)
			{
				continue;
			}
			Enumerator<Warp, NetRef<Warp>> enumerator = ((NetList<Warp, NetRef<Warp>>)(object)val.warps).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Warp current = enumerator.Current;
					if (current == null || string.IsNullOrWhiteSpace(current.TargetName))
					{
						continue;
					}
					string text2 = current.TargetName.Trim();
					if (hashSet.Add(text2))
					{
						dictionary[text2] = new WarpGraphHop
						{
							FromLocationName = text,
							WarpTile = new Point(current.X, current.Y),
							NextEntryTile = new Point(current.TargetX, current.TargetY)
						};
						if (MatchesLocationIdentity(text2, destination))
						{
							BuildRouteLegs(startLocationName, text2, dictionary, destination, destinationTile, legs);
							return true;
						}
						queue.Enqueue((text2, num + 1));
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		return false;
	}

	private static void BuildRouteLegs(string startLocationName, string goalLocationName, Dictionary<string, WarpGraphHop> cameFrom, GameLocation destination, Point destinationTile, List<CommuteWalkLeg> legs)
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		List<string> list = new List<string>();
		string text = goalLocationName;
		while (!string.Equals(text, startLocationName, StringComparison.OrdinalIgnoreCase))
		{
			list.Add(text);
			if (!cameFrom.TryGetValue(text, out WarpGraphHop value))
			{
				legs.Clear();
				return;
			}
			text = value.FromLocationName;
		}
		list.Reverse();
		for (int i = 0; i < list.Count - 1; i++)
		{
			WarpGraphHop warpGraphHop = cameFrom[list[i + 1]];
			legs.Add(new CommuteWalkLeg
			{
				LocationName = warpGraphHop.FromLocationName,
				TargetTile = warpGraphHop.WarpTile,
				NextLocationName = list[i + 1],
				NextEntryTile = warpGraphHop.NextEntryTile
			});
		}
		legs.Add(new CommuteWalkLeg
		{
			LocationName = (destination.NameOrUniqueName ?? destination.Name),
			TargetTile = destinationTile
		});
	}

	public bool TryStartPath(NPC npc, GameLocation location, Point destinationTile, bool logFailure = true)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		if (!TryCreatePathFindController(npc, location, destinationTile, out object controller, logFailure))
		{
			return false;
		}
		PathFindController val = (PathFindController)((controller is PathFindController) ? controller : null);
		if (val == null)
		{
			return false;
		}
		((Character)npc).controller = val;
		return true;
	}

	public bool TryStartVillagerPath(NPC npc, GameLocation location, Point destinationTile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		Stack<Point> stack = PathFindController.findPathForNPCSchedules(((Character)npc).TilePoint, destinationTile, location, 30000, (Character)(object)npc);
		if (stack != null && stack.Count > 0)
		{
			_monitor.Log($"Villager path for {((Character)npc).Name} on {location.Name} to ({destinationTile.X},{destinationTile.Y}): schedule planner, {stack.Count} tiles.", (LogLevel)0);
			((Character)npc).controller = new PathFindController(stack, location, (Character)(object)npc, destinationTile);
			return true;
		}
		bool flag = TryStartPath(npc, location, destinationTile, logFailure: false);
		_monitor.Log($"Villager path for {((Character)npc).Name} on {location.Name} to ({destinationTile.X},{destinationTile.Y}): schedule planner found none, general planner {(flag ? "started" : "found none")}.", (LogLevel)0);
		return flag;
	}

	public bool IsPathComplete(NPC npc)
	{
		if (((Character)npc).controller == null)
		{
			return !HasTemporaryController(npc);
		}
		if (!TryGetMemberValue(((Character)npc).controller, "pathToEndPoint", out object value) || !(value is IEnumerable enumerable))
		{
			return false;
		}
		IEnumerator enumerator = enumerable.GetEnumerator();
		try
		{
			return !enumerator.MoveNext();
		}
		finally
		{
			IDisposable disposable = enumerator as IDisposable;
			if (disposable != null)
			{
				disposable.Dispose();
			}
		}
	}

	public void TakeControlForDuty(NPC npc)
	{
		((Character)npc).controller = null;
		TrySetMemberValue(npc, "temporaryController", null);
		TrySetMemberValue(npc, "followSchedule", false);
		if (!npc.ignoreScheduleToday || !_ignoreScheduleBeforeDuty.ContainsKey(((Character)npc).Name))
		{
			_ignoreScheduleBeforeDuty[((Character)npc).Name] = npc.ignoreScheduleToday;
		}
		npc.ignoreScheduleToday = true;
		((Character)npc).Halt();
	}

	private void RestoreScheduleCheck(NPC npc)
	{
		if (_ignoreScheduleBeforeDuty.Remove(((Character)npc).Name, out var value))
		{
			npc.ignoreScheduleToday = value;
		}
	}

	public void ReleaseToSchedule(NPC npc, string locationName, Point tile, int facingDirection, int timeOfDay)
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		RestoreScheduleCheck(npc);
		((Character)npc).controller = null;
		TrySetMemberValue(npc, "temporaryController", null);
		TrySetMemberValue(npc, "followSchedule", true);
		((Character)npc).Halt();
		if (TryResolveScheduledDestination(npc, timeOfDay, out string locationName2, out Point tile2, out int facingDirection2))
		{
			locationName = locationName2;
			tile = tile2;
			facingDirection = facingDirection2;
		}
		if (!string.IsNullOrWhiteSpace(locationName))
		{
			GameLocation locationFromName = Game1.getLocationFromName(locationName);
			if (locationFromName != null && _walkabilityService.TryFindNearestWalkableTile(locationFromName, tile, 16, (Character?)(object)npc, out var safeTile))
			{
				tile = safeTile;
			}
			GameLocation currentLocation = ((Character)npc).currentLocation;
			if (!string.Equals((currentLocation != null) ? currentLocation.Name : null, locationName, StringComparison.OrdinalIgnoreCase))
			{
				Game1.warpCharacter(npc, locationName, new Vector2((float)tile.X, (float)tile.Y));
			}
			else
			{
				((Character)npc).setTileLocation(new Vector2((float)tile.X, (float)tile.Y));
			}
		}
		((Character)npc).faceDirection(facingDirection);
		TryCallCheckSchedule(npc, timeOfDay);
	}

	public void ResumeScheduleFromCurrentLocation(NPC npc, int timeOfDay)
	{
		RestoreScheduleCheck(npc);
		((Character)npc).controller = null;
		TrySetMemberValue(npc, "temporaryController", null);
		TrySetMemberValue(npc, "followSchedule", true);
		((Character)npc).Halt();
		TryCallCheckSchedule(npc, timeOfDay);
	}

	private static bool TryResolveScheduledDestination(NPC npc, int timeOfDay, out string locationName, out Point tile, out int facingDirection)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		locationName = string.Empty;
		tile = Point.Zero;
		facingDirection = ((Character)npc).FacingDirection;
		if (npc.Schedule == null || npc.Schedule.Count == 0)
		{
			return false;
		}
		foreach (KeyValuePair<int, SchedulePathDescription> item in npc.Schedule.OrderBy((KeyValuePair<int, SchedulePathDescription> candidate) => candidate.Key))
		{
			if (item.Key > timeOfDay)
			{
				break;
			}
			if (TryReadScheduleLocation(item.Value, out string locationId))
			{
				locationName = locationId;
			}
			if (TryReadScheduleTile(item.Value, out var tile2))
			{
				tile = tile2;
			}
			if (TryReadScheduleFacing(item.Value, out var facingDirection2))
			{
				facingDirection = facingDirection2;
			}
		}
		return !string.IsNullOrWhiteSpace(locationName) && tile != Point.Zero;
	}

	public bool IsTileBlockedForNpc(GameLocation location, Point tile, NPC npc)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		Rectangle val = new Rectangle(tile.X * 64 + 1, tile.Y * 64 + 1, 62, 62);
		return location.isCollidingPosition(val, Game1.viewport, false, 0, false, (Character)(object)npc, true, false, false, false);
	}

	private bool TryCreatePathFindController(NPC npc, GameLocation location, Point targetTile, out object? controller, bool logFailure = true)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		controller = null;
		foreach (ConstructorInfo item in from ctor in typeof(PathFindController).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			orderby ctor.GetParameters().Length
			select ctor)
		{
			if (!TryBuildVerifiedPathFindControllerArguments(npc, location, targetTile, item.GetParameters(), out object[] args))
			{
				continue;
			}
			try
			{
				controller = item.Invoke(args);
				if (controller != null && HasUsablePath(controller))
				{
					return true;
				}
			}
			catch
			{
			}
			controller = null;
		}
		if (logFailure)
		{
			_monitor.Log($"Farmhand direct path unavailable for {((Character)npc).Name} -> ({targetTile.X},{targetTile.Y}) on {location.Name}; using fallback.", (LogLevel)1);
		}
		return false;
	}

	private static bool HasUsablePath(object controller)
	{
		if (!TryGetMemberValue(controller, "pathToEndPoint", out object value) || !(value is IEnumerable enumerable))
		{
			return false;
		}
		IEnumerator enumerator = enumerable.GetEnumerator();
		try
		{
			return enumerator.MoveNext();
		}
		finally
		{
			IDisposable disposable = enumerator as IDisposable;
			if (disposable != null)
			{
				disposable.Dispose();
			}
		}
	}

	private static bool TryBuildVerifiedPathFindControllerArguments(NPC npc, GameLocation location, Point targetTile, ParameterInfo[] parameters, out object?[] args)
	{
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		args = new object[parameters.Length];
		if (parameters.Length < 3 || !parameters[0].ParameterType.IsInstanceOfType(npc) || !parameters[1].ParameterType.IsInstanceOfType(location))
		{
			return false;
		}
		args[0] = npc;
		args[1] = location;
		bool flag = false;
		bool flag2 = false;
		for (int i = 2; i < parameters.Length; i++)
		{
			ParameterInfo parameterInfo = parameters[i];
			Type parameterType = parameterInfo.ParameterType;
			string parameterName = (parameterInfo.Name ?? string.Empty).Trim();
			if (!flag && parameterType == typeof(Point))
			{
				args[i] = targetTile;
				flag = true;
			}
			else if (!flag && parameterType == typeof(Vector2))
			{
				args[i] = (object)new Vector2((float)targetTile.X, (float)targetTile.Y);
				flag = true;
			}
			else if (parameterType == typeof(int))
			{
				if (!flag && IsPathFindTargetXParameter(parameterName) && i + 1 < parameters.Length && parameters[i + 1].ParameterType == typeof(int) && IsPathFindTargetYParameter((parameters[i + 1].Name ?? string.Empty).Trim()))
				{
					args[i] = targetTile.X;
					args[i + 1] = targetTile.Y;
					flag = true;
					i++;
				}
				else if (!flag2 && IsPathFindFacingParameter(parameterName))
				{
					args[i] = ((Character)npc).FacingDirection;
					flag2 = true;
				}
				else
				{
					args[i] = (parameterInfo.HasDefaultValue ? parameterInfo.DefaultValue : ((object)0));
				}
			}
			else if (parameterInfo.HasDefaultValue)
			{
				args[i] = parameterInfo.DefaultValue;
			}
			else if (parameterType == typeof(bool))
			{
				args[i] = false;
			}
			else if (parameterType == typeof(string))
			{
				args[i] = string.Empty;
			}
			else if (typeof(Delegate).IsAssignableFrom(parameterType) || parameterType.Name.IndexOf("endBehavior", StringComparison.OrdinalIgnoreCase) >= 0 || parameterType.Name.IndexOf("behavior", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				args[i] = null;
			}
			else
			{
				if (parameterType.IsValueType && (object)Nullable.GetUnderlyingType(parameterType) == null)
				{
					return false;
				}
				args[i] = null;
			}
		}
		return flag;
	}

	private static IEnumerable<Point> EnumerateOffsets(int radius)
	{
		for (int dy = -radius; dy <= radius; dy++)
		{
			for (int dx = -radius; dx <= radius; dx++)
			{
				if ((dx != 0 || dy != 0) && Math.Abs(dx) + Math.Abs(dy) <= radius)
				{
					yield return new Point(dx, dy);
				}
			}
		}
	}

	private static bool IsPathFindTargetXParameter(string parameterName)
	{
		return parameterName.Equals("x", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("endX", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("tileX", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("targetX", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsPathFindTargetYParameter(string parameterName)
	{
		return parameterName.Equals("y", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("endY", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("tileY", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("targetY", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsPathFindFacingParameter(string parameterName)
	{
		return parameterName.Contains("face", StringComparison.OrdinalIgnoreCase) || parameterName.Contains("direction", StringComparison.OrdinalIgnoreCase);
	}

	private static bool HasTemporaryController(NPC npc)
	{
		object value;
		return TryGetMemberValue(npc, "temporaryController", out value) && value != null;
	}

	private static bool TryCallCheckSchedule(NPC npc, int timeOfDay)
	{
		MethodInfo[] source = (from method in ((object)npc).GetType().GetMethods(BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			where string.Equals(method.Name, "checkSchedule", StringComparison.OrdinalIgnoreCase)
			select method).ToArray();
		MethodInfo methodInfo = source.FirstOrDefault((MethodInfo method) =>
		{
			ParameterInfo[] parameters = method.GetParameters();
			return parameters.Length == 1 && parameters[0].ParameterType == typeof(int);
		});
		if ((object)methodInfo != null)
		{
			try
			{
				methodInfo.Invoke(npc, new object[1] { timeOfDay });
				return true;
			}
			catch
			{
			}
		}
		MethodInfo methodInfo2 = source.FirstOrDefault((MethodInfo method) => method.GetParameters().Length == 0);
		if ((object)methodInfo2 == null)
		{
			return false;
		}
		try
		{
			methodInfo2.Invoke(npc, null);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryGetMemberValue(object instance, string memberName, out object? value)
	{
		value = null;
		MemberInfo memberInfo = FindCachedMember(instance.GetType(), memberName);
		if (memberInfo is PropertyInfo propertyInfo)
		{
			value = propertyInfo.GetValue(instance);
			return true;
		}
		if (memberInfo is FieldInfo fieldInfo)
		{
			value = fieldInfo.GetValue(instance);
			return true;
		}
		return false;
	}

	private static MemberInfo? FindCachedMember(Type type, string memberName)
	{
		string key = type.FullName + "|" + memberName;
		return MemberLookupCache.GetOrAdd(key, (string _, (Type type, string memberName, BindingFlags flags) state) =>
		{
			var (type2, name, bindingAttr) = state;
			return (MemberInfo?)(((object)type2.GetProperty(name, bindingAttr)) ?? ((object)type2.GetField(name, bindingAttr)));
		}, (type, memberName, BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
	}

	private bool TryFinalizeTransitionTiles(GameLocation fromLocation, GameLocation targetLocation, NPC npc, Point rawFromTile, Point rawToTile, out Point fromTile, out Point toTile)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		fromTile = rawFromTile;
		toTile = rawToTile;
		if (!_walkabilityService.IsTileWalkable(fromLocation, fromTile, (Character?)(object)npc) && !_walkabilityService.TryFindNearestWalkableTile(fromLocation, fromTile, 2, (Character?)(object)npc, out fromTile))
		{
			return false;
		}
		if (!_walkabilityService.IsTileWalkable(targetLocation, toTile, (Character?)(object)npc) && !_walkabilityService.TryFindNearestWalkableTile(targetLocation, toTile, 2, (Character?)(object)npc, out toTile))
		{
			return false;
		}
		return true;
	}

	private static Point ResolveDoorArrivalTile(GameLocation targetLocation, GameLocation sourceLocation)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		if ((((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)targetLocation.doors)?.Pairs).HasValue)
		{
			Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)targetLocation.doors).Pairs.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					KeyValuePair<Point, string> current = enumerator.Current;
					if (MatchesLocationIdentity(current.Value, sourceLocation))
					{
						return new Point(current.Key.X, current.Key.Y);
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		Enumerator<Warp, NetRef<Warp>> enumerator2 = ((NetList<Warp, NetRef<Warp>>)(object)targetLocation.warps).GetEnumerator();
		try
		{
			while (enumerator2.MoveNext())
			{
				Warp current2 = enumerator2.Current;
				if (MatchesLocationIdentity(current2.TargetName, sourceLocation))
				{
					return new Point(current2.X, current2.Y);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
		}
		return Point.Zero;
	}

	private static GameLocation? ResolveLocationByIdentity(string locationIdentity)
	{
		string trimmedIdentity = locationIdentity.Trim();
		if (string.IsNullOrWhiteSpace(trimmedIdentity))
		{
			return null;
		}
		return Game1.locations.FirstOrDefault((GameLocation location) => string.Equals(location.NameOrUniqueName, trimmedIdentity, StringComparison.OrdinalIgnoreCase)) ?? TryGetLocationFromName(trimmedIdentity, isStructure: true) ?? Game1.getLocationFromName(trimmedIdentity) ?? Game1.locations.FirstOrDefault((GameLocation location) => string.Equals(location.Name, trimmedIdentity, StringComparison.OrdinalIgnoreCase));
	}

	private static GameLocation? TryGetLocationFromName(string name, bool isStructure)
	{
		MethodInfo method = typeof(Game1).GetMethod("getLocationFromName", BindingFlags.Static | BindingFlags.Public, null, new Type[2]
		{
			typeof(string),
			typeof(bool)
		}, null);
		if ((object)method != null)
		{
			try
			{
				object? obj = method.Invoke(null, new object[2] { name, isStructure });
				return (GameLocation?)((obj is GameLocation) ? obj : null);
			}
			catch
			{
			}
		}
		return null;
	}

	private static bool MatchesLocationIdentity(string? locationIdentity, GameLocation targetLocation)
	{
		string text = locationIdentity?.Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return string.Equals(text, targetLocation.NameOrUniqueName, StringComparison.OrdinalIgnoreCase) || string.Equals(text, targetLocation.Name, StringComparison.OrdinalIgnoreCase);
	}

	private static bool TrySetMemberValue(object instance, string memberName, object? value)
	{
		MemberInfo memberInfo = FindCachedMember(instance.GetType(), memberName);
		if (memberInfo is PropertyInfo { CanWrite: not false } propertyInfo)
		{
			propertyInfo.SetValue(instance, value);
			return true;
		}
		if (memberInfo is FieldInfo fieldInfo)
		{
			fieldInfo.SetValue(instance, value);
			return true;
		}
		return false;
	}

	private static bool IsExternalEdgeWarp(GameLocation location, Warp warp)
	{
		if (string.IsNullOrWhiteSpace(warp.TargetName) || InternalFarmWarpTargets.Contains(warp.TargetName))
		{
			return false;
		}
		GameLocation locationFromName = Game1.getLocationFromName(warp.TargetName);
		if (locationFromName != null && !locationFromName.IsOutdoors)
		{
			return false;
		}
		Map map = location.Map;
		int num = Math.Max(0, ((map == null) ? 1 : map.Layers[0].LayerWidth) - 1);
		Map map2 = location.Map;
		int num2 = Math.Max(0, ((map2 == null) ? 1 : map2.Layers[0].LayerHeight) - 1);
		return warp.X <= 1 || warp.Y <= 1 || warp.X >= num - 1 || warp.Y >= num2 - 1;
	}

	private static int GetEdgeDistance(GameLocation location, Warp warp)
	{
		Map map = location.Map;
		int num = Math.Max(0, ((map == null) ? 1 : map.Layers[0].LayerWidth) - 1);
		Map map2 = location.Map;
		int num2 = Math.Max(0, ((map2 == null) ? 1 : map2.Layers[0].LayerHeight) - 1);
		return Math.Min(Math.Min(warp.X, warp.Y), Math.Min(num - warp.X, num2 - warp.Y));
	}

	private static bool TryReadScheduleLocation(object scheduleEntry, out string locationId)
	{
		locationId = string.Empty;
		string[] scheduleLocationMemberCandidates = ScheduleLocationMemberCandidates;
		foreach (string memberName in scheduleLocationMemberCandidates)
		{
			if (TryGetMemberValue(scheduleEntry, memberName, out object value) && value is string text && !string.IsNullOrWhiteSpace(text))
			{
				locationId = text;
				return true;
			}
		}
		return false;
	}

	private static bool TryReadScheduleTile(object scheduleEntry, out Point tile)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		tile = Point.Zero;
		string[] scheduleTileMemberCandidates = ScheduleTileMemberCandidates;
		foreach (string memberName in scheduleTileMemberCandidates)
		{
			if (TryGetMemberValue(scheduleEntry, memberName, out object value) && value != null)
			{
				if (value is Point val)
				{
					tile = val;
					return true;
				}
				if (value is Vector2 val2)
				{
					tile = new Point((int)val2.X, (int)val2.Y);
					return true;
				}
			}
		}
		return false;
	}

	private static bool TryReadScheduleFacing(object scheduleEntry, out int facingDirection)
	{
		facingDirection = 2;
		string[] scheduleFacingMemberCandidates = ScheduleFacingMemberCandidates;
		foreach (string memberName in scheduleFacingMemberCandidates)
		{
			if (TryGetMemberValue(scheduleEntry, memberName, out object value) && value is int num)
			{
				facingDirection = num;
				return true;
			}
		}
		return false;
	}
}
