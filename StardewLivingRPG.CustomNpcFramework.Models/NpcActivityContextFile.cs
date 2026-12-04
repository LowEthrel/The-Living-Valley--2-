using System;
using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcActivityContextFile
{
	public Dictionary<string, NpcActivityContextConfig> Npcs { get; set; } = new Dictionary<string, NpcActivityContextConfig>(StringComparer.OrdinalIgnoreCase);
}
