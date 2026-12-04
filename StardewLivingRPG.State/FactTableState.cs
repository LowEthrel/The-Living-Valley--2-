using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class FactTableState
{
	public Dictionary<string, FactValue> Facts { get; set; } = new Dictionary<string, FactValue>();

	public Dictionary<string, ProcessedIntentValue> ProcessedIntents { get; set; } = new Dictionary<string, ProcessedIntentValue>();
}
