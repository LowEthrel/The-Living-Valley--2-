using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class PortraitEmotionProfilesFile
{
	public Dictionary<string, NpcPortraitProfileEntry> Npcs { get; set; } = new Dictionary<string, NpcPortraitProfileEntry>();
}
