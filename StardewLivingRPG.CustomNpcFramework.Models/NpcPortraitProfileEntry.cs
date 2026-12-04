using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class NpcPortraitProfileEntry
{
	public List<string> Aliases { get; set; } = new List<string>();

	public PortraitEmotionFrameMap DefaultFrames { get; set; } = new PortraitEmotionFrameMap();

	public List<PortraitVariantProfileEntry> Variants { get; set; } = new List<PortraitVariantProfileEntry>();
}
