using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class TranscriptArchiveState
{
	public Dictionary<string, NpcTranscriptArchive> Archives { get; set; } = new Dictionary<string, NpcTranscriptArchive>(StringComparer.OrdinalIgnoreCase);
}
