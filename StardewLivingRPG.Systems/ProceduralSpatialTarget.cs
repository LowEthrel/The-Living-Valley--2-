namespace StardewLivingRPG.Systems;

public sealed class ProceduralSpatialTarget
{
	public string TargetZoneId { get; set; } = string.Empty;

	public string TargetSpotRole { get; set; } = string.Empty;

	public string Reason { get; set; } = string.Empty;

	public int? TargetTileX { get; set; }

	public int? TargetTileY { get; set; }
}
