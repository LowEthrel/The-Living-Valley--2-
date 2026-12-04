using System;
using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcLoreFile
{
	public Dictionary<string, NpcLoreEntry> Npcs { get; set; } = new Dictionary<string, NpcLoreEntry>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> Locations { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
