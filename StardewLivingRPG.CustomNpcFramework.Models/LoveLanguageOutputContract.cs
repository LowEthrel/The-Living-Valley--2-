using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class LoveLanguageOutputContract
{
	public List<string> RequiredFields { get; set; } = new List<string>();

	public List<string> NextBeatAllowed { get; set; } = new List<string>();
}
