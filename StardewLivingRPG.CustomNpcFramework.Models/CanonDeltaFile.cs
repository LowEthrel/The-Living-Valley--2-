using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class CanonDeltaFile
{
	public List<string> AdditionalLocationTokens { get; set; } = new List<string>();

	public List<string> AdditionalTimelineAnchors { get; set; } = new List<string>();
}
