using System;
using System.Collections.Generic;
using StardewLivingRPG.Config;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcAmbientIndoorChatterService
{
	private readonly ModConfig _config;

	private readonly NpcResidenceService _residenceService;

	private readonly Dictionary<string, DateTime> _nextAllowedByLocation = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, DateTime> _nextAllowedByPair = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	public NpcAmbientIndoorChatterService(ModConfig config, NpcResidenceService residenceService)
	{
		_config = config;
		_residenceService = residenceService;
	}

	public bool SupportsLocation(GameLocation? location)
	{
		return location != null && !location.IsOutdoors && location.characters != null && location.characters.Count >= 2;
	}

	public bool TrySelectPair(GameLocation location, IEnumerable<NPC> occupants, out NPC? speaker, out NPC? listener)
	{
		speaker = null;
		listener = null;
		if (!SupportsLocation(location))
		{
			return false;
		}
		if (_nextAllowedByLocation.TryGetValue(location.Name, out var value) && DateTime.UtcNow < value)
		{
			return false;
		}
		float num = float.MinValue;
		foreach (NPC occupant in occupants)
		{
			foreach (NPC occupant2 in occupants)
			{
				if (occupant == null || occupant2 == null || occupant == occupant2)
				{
					continue;
				}
				string key = BuildPairKey(((Character)occupant).Name, ((Character)occupant2).Name);
				if (!_nextAllowedByPair.TryGetValue(key, out var value2) || !(DateTime.UtcNow < value2))
				{
					float num2 = ScorePair(location, occupant, occupant2);
					if (!(num2 <= num))
					{
						num = num2;
						speaker = occupant;
						listener = occupant2;
					}
				}
			}
		}
		if (speaker == null || listener == null)
		{
			return false;
		}
		return num >= 0.25f;
	}

	public void MarkStarted(GameLocation location, string npcA, string npcB)
	{
		int num = (IsHomeLike(location, npcA, npcB) ? 5 : 9);
		_nextAllowedByLocation[location.Name] = DateTime.UtcNow.AddSeconds(num);
		_nextAllowedByPair[BuildPairKey(npcA, npcB)] = DateTime.UtcNow.AddSeconds(num + 8);
	}

	private float ScorePair(GameLocation location, NPC npcA, NPC npcB)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Abs((int)((Character)npcA).Tile.X - (int)((Character)npcB).Tile.X) + Math.Abs((int)((Character)npcA).Tile.Y - (int)((Character)npcB).Tile.Y);
		if (num > _config.AutonomyFaceToFaceDistanceTiles)
		{
			return 0f;
		}
		float num2 = 0.22f;
		if (num <= 2)
		{
			num2 += 0.28f;
		}
		else if (num <= 4)
		{
			num2 += 0.2f;
		}
		string text = _residenceService.ResolveHomeLocation(((Character)npcA).Name, Game1.locations, npcA.DefaultMap ?? string.Empty);
		string text2 = _residenceService.ResolveHomeLocation(((Character)npcB).Name, Game1.locations, npcB.DefaultMap ?? string.Empty);
		if (string.Equals(text, location.Name, StringComparison.OrdinalIgnoreCase))
		{
			num2 += 0.2f;
		}
		if (string.Equals(text2, location.Name, StringComparison.OrdinalIgnoreCase))
		{
			num2 += 0.2f;
		}
		if (!string.IsNullOrWhiteSpace(text) && string.Equals(text, text2, StringComparison.OrdinalIgnoreCase) && string.Equals(text, location.Name, StringComparison.OrdinalIgnoreCase))
		{
			num2 += 0.24f;
		}
		if (location.Name.Contains("Saloon", StringComparison.OrdinalIgnoreCase))
		{
			num2 += 0.1f;
		}
		else if (!location.IsOutdoors)
		{
			num2 += 0.08f;
		}
		return num2;
	}

	private bool IsHomeLike(GameLocation location, string npcA, string npcB)
	{
		string a = _residenceService.ResolveHomeLocation(npcA, Game1.locations, string.Empty);
		string a2 = _residenceService.ResolveHomeLocation(npcB, Game1.locations, string.Empty);
		return string.Equals(a, location.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(a2, location.Name, StringComparison.OrdinalIgnoreCase);
	}

	private static string BuildPairKey(string npcA, string npcB)
	{
		return (string.Compare(npcA, npcB, StringComparison.OrdinalIgnoreCase) <= 0) ? (npcA + "|" + npcB) : (npcB + "|" + npcA);
	}
}
