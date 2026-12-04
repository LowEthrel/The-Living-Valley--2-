namespace StardewLivingRPG.Systems;

public sealed class FarmhandWorkerTemplate
{
	public string NpcId { get; }

	public string Description { get; }

	public int FarmingSkill { get; }

	public int RanchingSkill { get; }

	public string BirthSeason { get; }

	public int BirthDay { get; }

	public FarmhandWorkerTemplate(string npcId, string description, int farmingSkill, int ranchingSkill, string birthSeason, int birthDay)
	{
		NpcId = npcId;
		Description = description;
		FarmingSkill = farmingSkill;
		RanchingSkill = ranchingSkill;
		BirthSeason = birthSeason;
		BirthDay = birthDay;
	}
}
