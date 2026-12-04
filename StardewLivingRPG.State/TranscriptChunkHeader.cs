using System;

namespace StardewLivingRPG.State;

public sealed class TranscriptChunkHeader
{
	public string ChunkId { get; set; } = string.Empty;

	public string NpcId { get; set; } = string.Empty;

	public int DayRangeStart { get; set; }

	public int DayRangeEnd { get; set; }

	public int ExchangeCount { get; set; }

	public string Summary { get; set; } = string.Empty;

	public string[] TopKeywords { get; set; } = Array.Empty<string>();

	public int ImportanceMax { get; set; } = 1;

	public string CompressionCodec { get; set; } = "gzip";

	public string CompressedPayloadBase64 { get; set; } = string.Empty;
}
