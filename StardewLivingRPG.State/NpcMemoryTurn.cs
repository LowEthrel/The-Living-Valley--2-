using System;

namespace StardewLivingRPG.State;

public sealed class NpcMemoryTurn
{
	public int Day { get; set; }

	public string PlayerText { get; set; } = string.Empty;

	public string NpcText { get; set; } = string.Empty;

	public string[] Tags { get; set; } = Array.Empty<string>();
}
