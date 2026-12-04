using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Systems;

public sealed class LoveLanguageApplyResult
{
	public bool Applied { get; init; }

	public string Reason { get; init; } = string.Empty;

	public string ReasonCode { get; init; } = "OK";

	public string OutcomeId { get; init; } = string.Empty;

	public int FriendshipPointsApplied { get; init; }

	public IReadOnlyDictionary<string, int> AppliedAxisDeltas { get; init; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	public static LoveLanguageApplyResult Rejected(string reason, string reasonCode)
	{
		return new LoveLanguageApplyResult
		{
			Applied = false,
			Reason = reason,
			ReasonCode = (string.IsNullOrWhiteSpace(reasonCode) ? "E_ROMANCE_REJECTED" : reasonCode)
		};
	}

	public static LoveLanguageApplyResult Success(string outcomeId, int friendshipPointsApplied, IReadOnlyDictionary<string, int> appliedAxisDeltas)
	{
		return new LoveLanguageApplyResult
		{
			Applied = true,
			Reason = string.Empty,
			ReasonCode = "OK",
			OutcomeId = outcomeId,
			FriendshipPointsApplied = friendshipPointsApplied,
			AppliedAxisDeltas = appliedAxisDeltas
		};
	}
}
