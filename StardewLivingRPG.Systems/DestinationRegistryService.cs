using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class DestinationRegistryService
{
	public sealed class AutonomyLocation
	{
		public string LocationId { get; init; } = string.Empty;

		public string DisplayName { get; init; } = string.Empty;

		public string Category { get; init; } = "public";

		public string OwnerNpcId { get; init; } = string.Empty;

		public string[] HouseholdNpcIds { get; init; } = Array.Empty<string>();

		public string[] RoleTags { get; init; } = Array.Empty<string>();

		public int OpenTime { get; init; } = 600;

		public int CloseTime { get; init; } = 2600;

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

		public AutonomyLocation()
		{
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			DefaultTile = new Point(0, 0);
			base._002Ector();
		}
	}

	private IReadOnlyList<AutonomyLocation>? _cachedLocations;

	private int _cachedDay = -1;

	public void InvalidateCache()
	{
		_cachedLocations = null;
		_cachedDay = -1;
	}

	public IReadOnlyList<AutonomyLocation> BuildLocations(IEnumerable<GameLocation> worldLocations)
	{
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		WorldDate date = Game1.Date;
		int num = ((date != null) ? date.TotalDays : (-1));
		if (_cachedLocations != null && _cachedDay == num)
		{
			return _cachedLocations;
		}
		List<GameLocation> list = worldLocations.ToList();
		Dictionary<string, List<string>> npcHomeMap = BuildNpcHomeMap();
		List<AutonomyLocation> list2 = new List<AutonomyLocation>();
		foreach (GameLocation item in list)
		{
			if (item != null && !string.IsNullOrWhiteSpace(item.Name))
			{
				string text = item.Name.Trim();
				string text2 = InferCategory(text);
				string[] array = ResolveHousehold(text, npcHomeMap);
				string ownerNpcId = ((array.Length != 0) ? array[0] : string.Empty);
				list2.Add(new AutonomyLocation
				{
					LocationId = text,
					DisplayName = text,
					Category = text2,
					OwnerNpcId = ownerNpcId,
					HouseholdNpcIds = array,
					RoleTags = InferRoleTags(text, text2),
					OpenTime = ((text2 == "private") ? 900 : 600),
					CloseTime = ((text2 == "private") ? 2000 : 2600),
					DefaultTile = InferDefaultTile(item)
				});
			}
		}
		_cachedLocations = list2;
		_cachedDay = num;
		return list2;
	}

	public bool TryResolveVisitLocation(SaveState state, string visitorNpcId, string targetNpcId, int timeOfDay, IEnumerable<GameLocation> worldLocations, out AutonomyLocation location, out string reasonCode)
	{
		reasonCode = "ok";
		location = BuildLocations(worldLocations).FirstOrDefault((AutonomyLocation candidate) => candidate.HouseholdNpcIds.Contains(targetNpcId, StringComparer.OrdinalIgnoreCase) || (!string.IsNullOrWhiteSpace(candidate.OwnerNpcId) && candidate.OwnerNpcId.Equals(targetNpcId, StringComparison.OrdinalIgnoreCase))) ?? new AutonomyLocation();
		if (string.IsNullOrWhiteSpace(location.LocationId))
		{
			reasonCode = "target_home_missing";
			return false;
		}
		if (!IsVisitAllowed(state, visitorNpcId, location, timeOfDay, out reasonCode))
		{
			return false;
		}
		return true;
	}

	public bool TryResolveResidenceLocation(string npcId, IEnumerable<GameLocation> worldLocations, out AutonomyLocation location)
	{
		location = BuildLocations(worldLocations).FirstOrDefault((AutonomyLocation candidate) => candidate.HouseholdNpcIds.Contains(npcId, StringComparer.OrdinalIgnoreCase) || (!string.IsNullOrWhiteSpace(candidate.OwnerNpcId) && candidate.OwnerNpcId.Equals(npcId, StringComparison.OrdinalIgnoreCase))) ?? new AutonomyLocation();
		return !string.IsNullOrWhiteSpace(location.LocationId);
	}

	public bool IsVisitAllowed(SaveState state, string visitorNpcId, AutonomyLocation location, int timeOfDay, out string reasonCode)
	{
		reasonCode = "ok";
		if (timeOfDay < location.OpenTime || timeOfDay > location.CloseTime)
		{
			reasonCode = "closed_hours";
			return false;
		}
		if (!string.Equals(location.Category, "private", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string[] array;
		if (location.HouseholdNpcIds.Length != 0)
		{
			array = location.HouseholdNpcIds;
		}
		else
		{
			array = (string.IsNullOrWhiteSpace(location.OwnerNpcId) ? Array.Empty<string>() : new string[1] { location.OwnerNpcId });
		}
		if (array.Length == 0)
		{
			return false;
		}
		if (array.Any((string h) => string.Equals(h, visitorNpcId, StringComparison.OrdinalIgnoreCase)))
		{
			return true;
		}
		int num = int.MinValue;
		int num2 = 0;
		int num3 = 0;
		string[] array2 = array;
		foreach (string npcIdB in array2)
		{
			string key = PairEmotionService.BuildPairKey(visitorNpcId, npcIdB);
			state.Social.PairEmotions.TryGetValue(key, out NpcPairEmotionEntry value);
			int num5 = value?.Affinity ?? 0;
			int num6 = value?.Tension ?? 0;
			int num7 = value?.Avoidance ?? 0;
			if (num5 > num)
			{
				num = num5;
			}
			if (num7 > num2)
			{
				num2 = num7;
			}
			if (num6 > num3)
			{
				num3 = num6;
			}
		}
		if (num2 >= 50)
		{
			reasonCode = "avoidance";
			return false;
		}
		if (num3 >= 60)
		{
			reasonCode = "high_tension";
			return false;
		}
		if (num >= 40)
		{
			return true;
		}
		if (num >= 10 && timeOfDay >= 1000 && timeOfDay <= 1800)
		{
			return true;
		}
		reasonCode = "low_affinity";
		return false;
	}

	public AutonomyLocation ResolveFallbackLocation(string currentLocation, IEnumerable<GameLocation> worldLocations)
	{
		IReadOnlyList<AutonomyLocation> source = BuildLocations(worldLocations);
		return source.FirstOrDefault((AutonomyLocation candidate) => candidate.Category == "public" && (candidate.RoleTags.Contains("square", StringComparer.OrdinalIgnoreCase) || candidate.RoleTags.Contains("saloon", StringComparer.OrdinalIgnoreCase))) ?? source.FirstOrDefault((AutonomyLocation candidate) => candidate.LocationId.Equals(currentLocation, StringComparison.OrdinalIgnoreCase)) ?? source.FirstOrDefault() ?? new AutonomyLocation
		{
			LocationId = currentLocation,
			DisplayName = currentLocation
		};
	}

	private static string InferCategory(string locationName)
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

	private static Dictionary<string, List<string>> BuildNpcHomeMap()
	{
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		foreach (NPC allCharacter in Utility.getAllCharacters())
		{
			if (allCharacter != null && !string.IsNullOrWhiteSpace(((Character)allCharacter).Name) && !string.IsNullOrWhiteSpace(allCharacter.DefaultMap))
			{
				if (!dictionary.TryGetValue(allCharacter.DefaultMap, out var value))
				{
					value = new List<string>();
					dictionary[allCharacter.DefaultMap] = value;
				}
				value.Add(((Character)allCharacter).Name);
			}
		}
		return dictionary;
	}

	private static string[] ResolveHousehold(string locationId, Dictionary<string, List<string>> npcHomeMap)
	{
		List<string> value;
		return npcHomeMap.TryGetValue(locationId, out value) ? value.ToArray() : Array.Empty<string>();
	}

	private static string[] InferRoleTags(string locationName, string category)
	{
		List<string> list = new List<string>();
		if (category == "private")
		{
			list.Add("home");
		}
		if (locationName.Contains("Saloon", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("saloon");
		}
		if (locationName.Contains("Town", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("square");
		}
		if (locationName.Contains("Shop", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("shop");
		}
		if (locationName.Contains("Forest", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Mountain", StringComparison.OrdinalIgnoreCase) || locationName.Contains("Beach", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("nature");
		}
		if (list.Count == 0)
		{
			list.Add((category == "private") ? "home" : "public");
		}
		return list.ToArray();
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
