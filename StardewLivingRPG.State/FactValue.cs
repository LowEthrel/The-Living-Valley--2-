namespace StardewLivingRPG.State;

public sealed class FactValue
{
	public bool Value { get; set; }

	public int SetDay { get; set; }

	public int? TtlDays { get; set; }

	public string Source { get; set; } = "system";
}
