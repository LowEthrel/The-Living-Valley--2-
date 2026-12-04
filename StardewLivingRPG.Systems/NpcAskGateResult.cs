namespace StardewLivingRPG.Systems;

public sealed class NpcAskGateResult
{
	public NpcAskDecision Decision { get; init; }

	public string ReasonCode { get; init; } = string.Empty;

	public string PlayerFacingMessage { get; init; } = string.Empty;
}
