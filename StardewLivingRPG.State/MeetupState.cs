using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class MeetupState
{
	public List<MeetupEntry> Entries { get; set; } = new List<MeetupEntry>();
}
