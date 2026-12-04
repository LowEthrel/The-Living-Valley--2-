using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRoundLocaleCatalog
{
	public Dictionary<string, TownSquareMagicianRoundLocaleEntry> Rounds { get; set; } = new Dictionary<string, TownSquareMagicianRoundLocaleEntry>(StringComparer.OrdinalIgnoreCase);
}
