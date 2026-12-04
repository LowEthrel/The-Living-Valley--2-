namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianGuessResult
{
	public bool Accepted { get; set; }

	public bool Solved { get; set; }

	public bool RewardGranted { get; set; }

	public bool SessionEnded { get; set; }

	public TownSquareMagicianRewardGrant? RewardGrant { get; set; }

	public string Feedback { get; set; } = string.Empty;

	public TownSquareMagicianRoundView CurrentRound { get; set; } = new TownSquareMagicianRoundView();
}
