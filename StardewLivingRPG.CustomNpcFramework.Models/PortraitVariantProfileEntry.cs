using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class PortraitVariantProfileEntry
{
	public string Id { get; set; } = string.Empty;

	public int Priority { get; set; }

	public int FrameOffset { get; set; }

	public List<string> AppearanceIdContains { get; set; } = new List<string>();

	public List<string> Seasons { get; set; } = new List<string>();

	public List<string> Locations { get; set; } = new List<string>();

	public List<string> NpcNames { get; set; } = new List<string>();

	public PortraitEmotionFrameMap Frames { get; set; } = new PortraitEmotionFrameMap();
}
