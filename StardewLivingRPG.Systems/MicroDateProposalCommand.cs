namespace StardewLivingRPG.Systems;

public sealed class MicroDateProposalCommand
{
	public string ObjectiveType { get; init; } = string.Empty;

	public string ObjectivePayload { get; init; } = string.Empty;

	public string RewardBundle { get; init; } = string.Empty;

	public int ExpiryDays { get; init; } = 2;
}
