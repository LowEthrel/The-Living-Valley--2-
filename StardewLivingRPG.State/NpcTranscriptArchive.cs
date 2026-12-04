using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NpcTranscriptArchive
{
	public List<TranscriptExchange> RawExchanges { get; set; } = new List<TranscriptExchange>();

	public List<TranscriptChunkHeader> Chunks { get; set; } = new List<TranscriptChunkHeader>();

	public List<PendingTranscriptExchange> PendingExchanges { get; set; } = new List<PendingTranscriptExchange>();

	public int LastUpdatedDay { get; set; }
}
