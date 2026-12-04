using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianRoundDefinition
{
	public string Id { get; set; } = string.Empty;

	public string Season { get; set; } = string.Empty;

	public int Day { get; set; }

	public string Mode { get; set; } = "guess_number";

	public string Prompt { get; set; } = string.Empty;

	public string Answer { get; set; } = string.Empty;

	public int MinNumber { get; set; } = 1;

	public int MaxNumber { get; set; } = 20;

	public int MaxAttempts { get; set; } = 4;

	public int RewardGold { get; set; }

	public string OpeningLine { get; set; } = string.Empty;

	public string VictoryLine { get; set; } = string.Empty;

	public List<string> Clues { get; set; } = new List<string>();

	public List<string> AcceptedAnswers { get; set; } = new List<string>();

	public string RevealAnswer { get; set; } = string.Empty;
}
