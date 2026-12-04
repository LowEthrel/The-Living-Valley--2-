using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRoundLocaleEntry
{
	public string Prompt { get; set; } = string.Empty;

	public string OpeningLine { get; set; } = string.Empty;

	public string VictoryLine { get; set; } = string.Empty;

	public List<string> Clues { get; set; } = new List<string>();

	public List<string> Answers { get; set; } = new List<string>();

	public string RevealAnswer { get; set; } = string.Empty;
}
