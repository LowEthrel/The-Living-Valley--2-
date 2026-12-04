using System;
using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcModulesFile
{
	public Dictionary<string, NpcModuleConfig> Npcs { get; set; } = new Dictionary<string, NpcModuleConfig>(StringComparer.OrdinalIgnoreCase);
}
