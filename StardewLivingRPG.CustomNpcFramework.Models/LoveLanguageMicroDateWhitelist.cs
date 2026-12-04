using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class LoveLanguageMicroDateWhitelist
{
	public List<string> ObjectiveTypes { get; set; } = new List<string>();

	public List<string> RewardBundles { get; set; } = new List<string>();
}
