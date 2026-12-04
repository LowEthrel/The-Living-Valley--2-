namespace StardewLivingRPG.Systems;

public sealed class NpcIntentResolveResult
{
	public bool HasIntent { get; set; }

	public bool AppliedOk { get; set; }

	public bool IsDuplicate { get; set; }

	public bool IsRejected { get; set; }

	public string IntentId { get; set; } = string.Empty;

	public string Command { get; set; } = string.Empty;

	public string OutcomeId { get; set; } = string.Empty;

	public bool FallbackUsed { get; set; }

	public string Reason { get; set; } = string.Empty;

	public string ReasonCode { get; set; } = string.Empty;

	public QuestProposalResult? Proposal { get; set; }

	public static NpcIntentResolveResult None => new NpcIntentResolveResult
	{
		HasIntent = false
	};

	public static NpcIntentResolveResult Rejected(string reason, string code = "E_REJECT")
	{
		return new NpcIntentResolveResult
		{
			HasIntent = true,
			IsRejected = true,
			Reason = reason,
			ReasonCode = code
		};
	}

	public static NpcIntentResolveResult Duplicate(string intentId)
	{
		return new NpcIntentResolveResult
		{
			HasIntent = true,
			IsDuplicate = true,
			IntentId = intentId
		};
	}

	public static NpcIntentResolveResult Applied(string intentId, string command, string outcomeId, bool fallbackUsed, QuestProposalResult? proposal)
	{
		return new NpcIntentResolveResult
		{
			HasIntent = true,
			AppliedOk = true,
			IntentId = intentId,
			Command = command,
			OutcomeId = outcomeId,
			FallbackUsed = fallbackUsed,
			Proposal = proposal
		};
	}
}
