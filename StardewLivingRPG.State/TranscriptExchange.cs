using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class TranscriptExchange
{
	public string ExchangeId { get; set; } = string.Empty;

	public string RequestToken { get; set; } = string.Empty;

	public string NpcId { get; set; } = string.Empty;

	public string NpcDisplayName { get; set; } = string.Empty;

	public int Day { get; set; }

	public int TimeOfDay { get; set; }

	public string Season { get; set; } = "spring";

	public int Year { get; set; } = 1;

	public string LocationName { get; set; } = string.Empty;

	public string ContextTag { get; set; } = "player_chat";

	public string PlayerText { get; set; } = string.Empty;

	public string NpcText { get; set; } = string.Empty;

	public string[] Keywords { get; set; } = Array.Empty<string>();

	public int Importance { get; set; } = 1;

	public string Visibility { get; set; } = "npc_only";

	public string CompletionState { get; set; } = "complete";

	public string SourceRefKind { get; set; } = "chat";

	public string SourceRefId { get; set; } = string.Empty;

	public List<string> LinkedImportantMemoryIds { get; set; } = new List<string>();
}
