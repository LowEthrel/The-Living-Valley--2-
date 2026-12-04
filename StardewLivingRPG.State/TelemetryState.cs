namespace StardewLivingRPG.State;

public sealed class TelemetryState
{
	public DailyTelemetry Daily { get; set; } = new DailyTelemetry();
}
