namespace StardewLivingRPG.State;

public sealed class ChickenRacer
{
	public string ChickenId { get; set; } = string.Empty;

	public string Archetype { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int ColorVariant { get; set; }

	public int BodyType { get; set; }

	public float BaseSpeed { get; set; }

	public float Stamina { get; set; }

	public float Luck { get; set; }

	public float Odds { get; set; }

	public float CalculateScore()
	{
		return BaseSpeed * 0.4f + Stamina * 0.35f + Luck * 0.25f;
	}
}
