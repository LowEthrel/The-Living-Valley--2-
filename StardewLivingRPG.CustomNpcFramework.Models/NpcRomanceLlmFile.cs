using System;
using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcRomanceLlmFile
{
	public Dictionary<string, LoveLanguageNpcConfig> Npcs { get; set; } = new Dictionary<string, LoveLanguageNpcConfig>(StringComparer.OrdinalIgnoreCase);
}
