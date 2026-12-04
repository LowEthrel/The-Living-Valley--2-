using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class RomanceState
{
	public Dictionary<string, LoveLanguageProfile> Profiles { get; set; } = new Dictionary<string, LoveLanguageProfile>(StringComparer.OrdinalIgnoreCase);

	public Dictionary<string, MicroDateState> ActiveMicroDates { get; set; } = new Dictionary<string, MicroDateState>(StringComparer.OrdinalIgnoreCase);
}
