namespace StardewLivingRPG.State;

public sealed class PersistentChicken
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int ColorVariant { get; set; }

	public int BodyType { get; set; }

	public string Archetype { get; set; } = string.Empty;

	public float BaseSpeed { get; set; }

	public float BaseStamina { get; set; }

	public float BaseLuck { get; set; }

	public int CareerRaces { get; set; }

	public int CareerWins { get; set; }

	public int CareerPlaces { get; set; }

	public long TotalGoldWonWith { get; set; }

	public long TotalGoldLostAgainst { get; set; }

	public float BiggestUpsetWinOdds { get; set; }

	public string Bio { get; set; } = string.Empty;
}
