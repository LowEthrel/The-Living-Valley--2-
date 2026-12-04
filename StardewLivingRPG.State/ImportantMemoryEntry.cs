using System;

namespace StardewLivingRPG.State;

public sealed class ImportantMemoryEntry
{
	public string MemoryId { get; set; } = string.Empty;

	public string Category { get; set; } = "event";

	public string Summary { get; set; } = string.Empty;

	public string[] Keywords { get; set; } = Array.Empty<string>();

	public int Importance { get; set; } = 1;

	public string Visibility { get; set; } = "npc_only";

	public string Status { get; set; } = "active";

	public string SourceRefKind { get; set; } = "chat_rule";

	public string SourceRefId { get; set; } = string.Empty;

	public string SourceExchangeId { get; set; } = string.Empty;

	public string EvidenceSnippet { get; set; } = string.Empty;

	public int CreatedDay { get; set; }

	public int LastUpdatedDay { get; set; }

	public int LastReferencedDay { get; set; }
}
