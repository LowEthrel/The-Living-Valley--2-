using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcContextSnapshot
{
	public string NpcId { get; init; } = string.Empty;

	public string CurrentLocation { get; init; } = string.Empty;

	public string HomeLocation { get; init; } = string.Empty;

	public int TimeOfDay { get; init; }

	public string Season { get; init; } = "spring";

	public bool IsRaining { get; init; }

	public bool IsFestivalDay { get; init; }

	public int RecentTownEventCount { get; init; }

	public IReadOnlyList<string> NearbyNpcIds { get; init; } = Array.Empty<string>();

	public IReadOnlyList<string> AllWorldNpcIds { get; init; } = Array.Empty<string>();
}
