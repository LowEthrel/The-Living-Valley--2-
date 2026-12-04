namespace StardewLivingRPG.Systems;

public sealed class MicroDateEligibilityResult
{
	public bool Eligible { get; init; }

	public string ReasonCode { get; init; } = "OK";

	public string Reason { get; init; } = string.Empty;

	public int Trust { get; init; }

	public int Safety { get; init; }

	public int PositiveSignals { get; init; }

	public string NextBeat { get; init; } = string.Empty;

	public bool HasActiveMicroDate { get; init; }

	public static MicroDateEligibilityResult Allowed(int trust, int safety, int positiveSignals, string nextBeat, bool hasActiveMicroDate)
	{
		return new MicroDateEligibilityResult
		{
			Eligible = true,
			ReasonCode = "OK",
			Reason = string.Empty,
			Trust = trust,
			Safety = safety,
			PositiveSignals = positiveSignals,
			NextBeat = nextBeat,
			HasActiveMicroDate = hasActiveMicroDate
		};
	}

	public static MicroDateEligibilityResult Denied(string reasonCode, string reason, int trust = 0, int safety = 0, int positiveSignals = 0, string nextBeat = "", bool hasActiveMicroDate = false)
	{
		return new MicroDateEligibilityResult
		{
			Eligible = false,
			ReasonCode = (string.IsNullOrWhiteSpace(reasonCode) ? "E_ROMANCE_MICRO_DATE_GATE" : reasonCode),
			Reason = (reason ?? string.Empty),
			Trust = trust,
			Safety = safety,
			PositiveSignals = positiveSignals,
			NextBeat = (nextBeat ?? string.Empty),
			HasActiveMicroDate = hasActiveMicroDate
		};
	}
}
