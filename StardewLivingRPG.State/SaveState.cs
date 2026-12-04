using StardewLivingRPG.Config;

namespace StardewLivingRPG.State;

public sealed class SaveState
{
	public string Version { get; set; } = "0.5.0";

	public SaveConfig Config { get; set; } = new SaveConfig();

	public CalendarState Calendar { get; set; } = new CalendarState();

	public EconomyState Economy { get; set; } = new EconomyState();

	public SocialState Social { get; set; } = new SocialState();

	public QuestState Quests { get; set; } = new QuestState();

	public FactTableState Facts { get; set; } = new FactTableState();

	public NewspaperState Newspaper { get; set; } = new NewspaperState();

	public TelemetryState Telemetry { get; set; } = new TelemetryState();

	public NpcMemoryState NpcMemory { get; set; } = new NpcMemoryState();

	public TranscriptArchiveState TranscriptArchive { get; set; } = new TranscriptArchiveState();

	public TownMemoryState TownMemory { get; set; } = new TownMemoryState();

	public RomanceState Romance { get; set; } = new RomanceState();

	public PlayerFamilyState PlayerFamily { get; set; } = new PlayerFamilyState();

	public MiniGameState MiniGames { get; set; } = new MiniGameState();

	public AutonomySaveState Autonomy { get; set; } = new AutonomySaveState();

	public FarmhandState Farmhand { get; set; } = new FarmhandState();

	public MeetupState Meetups { get; set; } = new MeetupState();

	public static SaveState CreateDefault()
	{
		return new SaveState();
	}

	public void ApplyConfig(ModConfig config)
	{
		Config.Mode = config.Mode;
		Config.PriceFloorPct = config.PriceFloorPct;
		Config.PriceCeilingPct = config.PriceCeilingPct;
		Config.DailyPriceDeltaCapPct = config.DailyPriceDeltaCapPct;
	}
}
