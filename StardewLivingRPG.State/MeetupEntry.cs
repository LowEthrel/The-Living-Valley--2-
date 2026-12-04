namespace StardewLivingRPG.State;

public sealed class MeetupEntry
{
	public string MeetupId { get; set; } = string.Empty;

	public string NpcName { get; set; } = string.Empty;

	public int Day { get; set; }

	public int Time { get; set; }

	public string PlaceKey { get; set; } = string.Empty;

	public string PlaceLabel { get; set; } = string.Empty;

	public string LocationName { get; set; } = string.Empty;

	public int TileX { get; set; }

	public int TileY { get; set; }

	public int CreatedDay { get; set; }

	public string Status { get; set; } = "scheduled";
}
