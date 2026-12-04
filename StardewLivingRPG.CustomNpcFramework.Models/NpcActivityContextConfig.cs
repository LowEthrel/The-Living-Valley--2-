using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcActivityContextConfig
{
	public string FallbackActivity { get; set; } = string.Empty;

	public List<NpcActivityHotspotConfig> Hotspots { get; set; } = new List<NpcActivityHotspotConfig>();
}
