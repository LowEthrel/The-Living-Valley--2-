using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class PlayerFamilyState
{
	public string SpouseNpcId { get; set; } = string.Empty;

	public string SpouseName { get; set; } = string.Empty;

	public List<PlayerChildProfile> Children { get; set; } = new List<PlayerChildProfile>();

	public bool IsMarried { get; set; }

	public bool IsParent { get; set; }

	public int LastDetectedDay { get; set; }

	public int FactVersion { get; set; } = 1;
}
