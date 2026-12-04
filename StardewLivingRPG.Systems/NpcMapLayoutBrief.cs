using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace StardewLivingRPG.Systems;

public sealed class NpcMapLayoutBrief
{
	public string LocationId { get; init; } = string.Empty;

	public string Summary { get; init; } = string.Empty;

	public string[] Blockers { get; init; } = Array.Empty<string>();

	public string[] KeepClearZones { get; init; } = Array.Empty<string>();

	public string[] SocialNorms { get; init; } = Array.Empty<string>();

	public Rectangle[] KeepClearAreas { get; init; } = Array.Empty<Rectangle>();

	public Dictionary<string, Rectangle[]> ZoneAreas { get; init; } = new Dictionary<string, Rectangle[]>(StringComparer.OrdinalIgnoreCase);
}
