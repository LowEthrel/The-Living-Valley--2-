using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class InterestState
{
	public int Influence { get; set; }

	public int Trust { get; set; }

	public List<string> Priorities { get; set; } = new List<string>();
}
