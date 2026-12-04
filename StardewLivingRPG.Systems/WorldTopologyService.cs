using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.State;
using StardewValley;
using StardewValley.Network;

namespace StardewLivingRPG.Systems;

public sealed class WorldTopologyService
{
	private WorldGraph? _cachedGraph;

	private int _cachedDay = -1;

	public WorldGraph BuildGraph(IEnumerable<GameLocation> locations)
	{
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_034b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		WorldDate date = Game1.Date;
		int num = ((date != null) ? date.TotalDays : (-1));
		if (_cachedGraph != null && _cachedDay == num)
		{
			return _cachedGraph;
		}
		List<GameLocation> list = locations.Where((GameLocation location) => location != null && !string.IsNullOrWhiteSpace(location.Name)).ToList();
		Dictionary<string, GameLocation> dictionary = new Dictionary<string, GameLocation>(StringComparer.OrdinalIgnoreCase);
		foreach (GameLocation item in list)
		{
			string text = item.Name?.Trim();
			if (!string.IsNullOrWhiteSpace(text) && !dictionary.ContainsKey(text))
			{
				dictionary[text] = item;
			}
		}
		WorldGraph worldGraph = new WorldGraph();
		foreach (GameLocation item2 in list)
		{
			string text2 = item2.Name.Trim();
			if (worldGraph.Nodes.ContainsKey(text2))
			{
				continue;
			}
			string category = InferCategory(text2, item2);
			worldGraph.Nodes[text2] = new TopologyNode
			{
				LocationId = text2,
				Category = category,
				OwnerNpcId = InferPrimaryOwner(text2, item2),
				HouseholdNpcIds = ResolveHousehold(text2, item2),
				DefaultTile = InferDefaultTile(item2),
				IsInterior = !item2.IsOutdoors
			};
			if (!worldGraph.AdjacencyBySource.ContainsKey(text2))
			{
				worldGraph.AdjacencyBySource[text2] = new List<TopologyEdge>();
			}
			if (item2.warps != null)
			{
				Enumerator<Warp, NetRef<Warp>> enumerator3 = ((NetList<Warp, NetRef<Warp>>)(object)item2.warps).GetEnumerator();
				try
				{
					while (enumerator3.MoveNext())
					{
						Warp current3 = enumerator3.Current;
						if (current3 != null && !string.IsNullOrWhiteSpace(current3.TargetName))
						{
							worldGraph.AdjacencyBySource[text2].Add(new TopologyEdge
							{
								FromLocationId = text2,
								ToLocationId = current3.TargetName.Trim(),
								WarpFromTile = new Point(current3.X, current3.Y),
								WarpToTile = new Point(current3.TargetX, current3.TargetY),
								EstimatedTravelMinutes = 5,
								IsWarp = true
							});
						}
					}
				}
				finally
				{
					((IDisposable)enumerator3/*cast due to constrained. prefix*/).Dispose();
				}
			}
			if (!(((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)item2.doors)?.Pairs).HasValue)
			{
				continue;
			}
			Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator4 = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)item2.doors).Pairs.GetEnumerator();
			try
			{
				while (enumerator4.MoveNext())
				{
					KeyValuePair<Point, string> current4 = enumerator4.Current;
					if (!string.IsNullOrWhiteSpace(current4.Value))
					{
						string text3 = current4.Value.Trim();
						worldGraph.AdjacencyBySource[text2].Add(new TopologyEdge
						{
							FromLocationId = text2,
							ToLocationId = text3,
							WarpFromTile = new Point(current4.Key.X, current4.Key.Y),
							WarpToTile = ResolveDoorArrivalTile(dictionary, text2, text3),
							EstimatedTravelMinutes = 2,
							IsDoor = true
						});
					}
				}
			}
			finally
			{
				((IDisposable)enumerator4/*cast due to constrained. prefix*/).Dispose();
			}
		}
		List<TopologyEdge>[] array = worldGraph.AdjacencyBySource.Values.ToArray();
		foreach (List<TopologyEdge> list2 in array)
		{
			foreach (TopologyEdge item3 in list2)
			{
				if (!worldGraph.AdjacencyBySource.ContainsKey(item3.ToLocationId))
				{
					worldGraph.AdjacencyBySource[item3.ToLocationId] = new List<TopologyEdge>();
				}
			}
		}
		_cachedGraph = worldGraph;
		_cachedDay = num;
		return worldGraph;
	}

	public List<TopologyEdge>? FindRoute(WorldGraph graph, string fromLocationId, string toLocationId)
	{
		if (string.Equals(fromLocationId, toLocationId, StringComparison.OrdinalIgnoreCase))
		{
			return new List<TopologyEdge>();
		}
		Queue<string> queue = new Queue<string>();
		Dictionary<string, TopologyEdge> dictionary = new Dictionary<string, TopologyEdge>(StringComparer.OrdinalIgnoreCase);
		queue.Enqueue(fromLocationId);
		dictionary[fromLocationId] = null;
		while (queue.Count > 0)
		{
			string key = queue.Dequeue();
			if (!graph.AdjacencyBySource.TryGetValue(key, out List<TopologyEdge> value))
			{
				continue;
			}
			foreach (TopologyEdge item in value)
			{
				if (dictionary.ContainsKey(item.ToLocationId))
				{
					continue;
				}
				dictionary[item.ToLocationId] = item;
				if (string.Equals(item.ToLocationId, toLocationId, StringComparison.OrdinalIgnoreCase))
				{
					List<TopologyEdge> list = new List<TopologyEdge>();
					string key2 = toLocationId;
					TopologyEdge value2;
					while (dictionary.TryGetValue(key2, out value2) && value2 != null)
					{
						list.Add(value2);
						key2 = value2.FromLocationId;
					}
					list.Reverse();
					return list;
				}
				queue.Enqueue(item.ToLocationId);
			}
		}
		return null;
	}

	public int EstimateTotalMinutes(List<TopologyEdge>? route)
	{
		if (route == null || route.Count == 0)
		{
			return 0;
		}
		return route.Sum((TopologyEdge edge) => edge.EstimatedTravelMinutes);
	}

	public string[] ResolveHousehold(string locationId, GameLocation location)
	{
		List<string> list = new List<string>();
		foreach (NPC allCharacter in Utility.getAllCharacters())
		{
			if (allCharacter != null && !string.IsNullOrWhiteSpace(((Character)allCharacter).Name) && string.Equals(allCharacter.DefaultMap, locationId, StringComparison.OrdinalIgnoreCase))
			{
				list.Add(((Character)allCharacter).Name);
			}
		}
		return list.ToArray();
	}

	public void InvalidateCache()
	{
		_cachedGraph = null;
		_cachedDay = -1;
	}

	private static Point ResolveDoorArrivalTile(Dictionary<string, GameLocation> locationByName, string sourceLocationId, string targetLocationId)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		if (!locationByName.TryGetValue(targetLocationId, out GameLocation value) || !(((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)value.doors)?.Pairs).HasValue)
		{
			return Point.Zero;
		}
		Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)value.doors).Pairs.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<Point, string> current = enumerator.Current;
				if (string.Equals(current.Value?.Trim(), sourceLocationId, StringComparison.OrdinalIgnoreCase))
				{
					return new Point(current.Key.X, current.Key.Y);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return Point.Zero;
	}

	private static string InferCategory(string locationName, GameLocation location)
	{
		if (locationName.Contains("House", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Cabin", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Trailer", StringComparison.OrdinalIgnoreCase) || locationName.Contains("FarmHouse", StringComparison.OrdinalIgnoreCase))
		{
			return "private";
		}
		if (locationName.Contains("Shop", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Hospital", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Saloon", StringComparison.OrdinalIgnoreCase))
		{
			return "semi_private";
		}
		return "public";
	}

	private static string? InferPrimaryOwner(string locationId, GameLocation location)
	{
		foreach (NPC allCharacter in Utility.getAllCharacters())
		{
			if (allCharacter != null && !string.IsNullOrWhiteSpace(((Character)allCharacter).Name) && string.Equals(allCharacter.DefaultMap, locationId, StringComparison.OrdinalIgnoreCase))
			{
				return ((Character)allCharacter).Name;
			}
		}
		return null;
	}

	private static Point InferDefaultTile(GameLocation location)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		NetCollection<NPC> characters = location.characters;
		if (characters != null && characters.Count > 0)
		{
			NPC val = location.characters[0];
			return new Point((int)((Character)val).Tile.X, (int)((Character)val).Tile.Y);
		}
		return Point.Zero;
	}
}
