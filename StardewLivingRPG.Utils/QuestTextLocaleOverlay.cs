using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Utils;

public sealed class QuestTextLocaleOverlay
{
	public Dictionary<string, List<string>> TitleVariants { get; set; } = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> SummaryTemplates { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, string> Messages { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
