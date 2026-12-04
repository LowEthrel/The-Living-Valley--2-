namespace StardewLivingRPG.State;

public sealed class MicroDateState
{
	public string ObjectiveType { get; set; } = string.Empty;

	public string ObjectivePayload { get; set; } = string.Empty;

	public string RewardBundle { get; set; } = string.Empty;

	public int IssuedDay { get; set; }

	public int ExpiresDay { get; set; }

	public string Status { get; set; } = "active";
}
