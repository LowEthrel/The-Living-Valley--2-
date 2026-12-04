using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcListFile
{
	public List<NpcIdentityEntry> Npcs { get; set; } = new List<NpcIdentityEntry>();
}
