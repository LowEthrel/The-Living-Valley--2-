using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcResidenceService
{
	private readonly DestinationRegistryService _destinationRegistryService;

	public NpcResidenceService(DestinationRegistryService destinationRegistryService)
	{
		_destinationRegistryService = destinationRegistryService;
	}

	public string ResolveHomeLocation(string npcId, IEnumerable<GameLocation> worldLocations, string fallbackLocation = "Town")
	{
		if (string.IsNullOrWhiteSpace(npcId))
		{
			return fallbackLocation;
		}
		NPC val = Game1.getCharacterFromName(npcId, true, false) ?? Utility.getAllCharacters().FirstOrDefault((NPC candidate) => candidate != null && string.Equals(((Character)candidate).Name, npcId, StringComparison.OrdinalIgnoreCase));
		if (val != null && !string.IsNullOrWhiteSpace(val.DefaultMap))
		{
			return val.DefaultMap;
		}
		if (_destinationRegistryService.TryResolveResidenceLocation(npcId, worldLocations, out DestinationRegistryService.AutonomyLocation location) && !string.IsNullOrWhiteSpace(location.LocationId))
		{
			return location.LocationId;
		}
		return fallbackLocation;
	}
}
