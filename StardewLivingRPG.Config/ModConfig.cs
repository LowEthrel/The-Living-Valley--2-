using System.Runtime.CompilerServices;
using StardewModdingAPI;

namespace StardewLivingRPG.Config;

public sealed class ModConfig
{
	public string Mode { get; set; } = "cozy_canon";

	public float PriceFloorPct { get; set; } = 0.8f;

	public float PriceCeilingPct { get; set; } = 1.4f;

	public float DailyPriceDeltaCapPct { get; set; } = 0.1f;

	public SButton OpenBoardKey
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public SButton OpenNewspaperKey
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public SButton OpenRumorBoardKey
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public SButton OpenFarmhandBoardKey
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public bool EnablePlayer2 { get; set; }

	public string Player2ApiBaseUrl { get; set; }

	public string Player2LocalAuthBaseUrl { get; set; }

	public string Player2DeviceAuthBaseUrl { get; set; }

	public int Player2DeviceAuthTimeoutSeconds { get; set; }

	public bool Player2BlockChatWhenLowJoules { get; set; }

	public int Player2MinJoulesToChat { get; set; }

	public string Player2ConnectionMode { get; set; }

	public bool Player2DesktopGameScoped { get; set; }

	public string LlmProvider { get; set; }

	public string OpenRouterApiKey { get; set; }

	public string OpenRouterModel { get; set; }

	public string OpenRouterBaseUrl { get; set; }

	public int OpenRouterMaxRequestsPerMinute { get; set; }

	public int OpenRouterMaxRequestsPerDay { get; set; }

	public bool EnableNewspaper { get; set; }

	public bool EnableLivingMarket { get; set; }

	public bool EnableRequestBoard { get; set; }

	public bool EnableFarmhands { get; set; }

	public bool EnableChickenRaces { get; set; }

	public bool EnableAmbientNpcConversations { get; set; }

	public string ValleyButtonCorner { get; set; }

	public string PlayerAiPrompt { get; set; }

	public string LocalLlmBaseUrl { get; set; }

	public string LocalLlmModel { get; set; }

	public bool StrictNpcTemplateValidation { get; set; }

	public bool EnableAmbientConsequencePipeline { get; set; }

	public int AmbientRecordTownEventDailyCap { get; set; }

	public bool EnableAmbientNpcMultiTurn { get; set; }

	public int AmbientNpcConversationTurnDepth { get; set; }

	public int AmbientNpcConversationDailyLimit { get; set; }

	public int AmbientNpcPairCooldownDays { get; set; }

	public bool EnableAmbientNpcOverhearMoments { get; set; }

	public int AmbientNpcOverhearCadenceDays { get; set; }

	public bool EnableAutonomousRoutines { get; set; }

	public bool ShowUnhiredFarmhandsAroundTown { get; set; }

	public int AutonomyMaxBlocksPerDay { get; set; }

	public int AutonomyMaxHomeVisitsPerDay { get; set; }

	public int AutonomyMaxReplansPerBlock { get; set; }

	public int AutonomyLocationRevisitCooldownMinutes { get; set; }

	public int AutonomyNpcRevisitCooldownMinutes { get; set; }

	public int AutonomyMinEncounterIntervalMinutes { get; set; }

	public int AutonomyMaxEncountersPerNpcPerDay { get; set; }

	public float AutonomyEncounterScoreThreshold { get; set; }

	public int AutonomyFaceToFaceEncounterChancePct { get; set; }

	public int PairEmotionMaxDeltaPerCommand { get; set; }

	public int PairEmotionMaxDeltaPerDayPerAxis { get; set; }

	public int BubbleMaxChars { get; set; }

	public float BubbleDurationMultiplier { get; set; }

	public int BubbleMinDurationMs { get; set; }

	public int BubbleMaxDurationMs { get; set; }

	public int BubblePauseBetweenMs { get; set; }

	public int AutonomyMinimumConversationTurns { get; set; }

	public int AutonomyMaximumConversationTurns { get; set; }

	public bool AutonomyRequireConversationClosing { get; set; }

	public float AutonomyIntensityCozy { get; set; }

	public float AutonomyIntensityStory { get; set; }

	public float AutonomyIntensityChaos { get; set; }

	public bool EnableCrossMapAutonomy { get; set; }

	public int AutonomyMaxTravelMinutesPerBlock { get; set; }

	public int AutonomyMaxWaitForTargetMinutes { get; set; }

	public int AutonomyCrossMapReplanLimit { get; set; }

	public bool AutonomyPrivateVisitFallbackToPublic { get; set; }

	public int AutonomyFaceToFaceDistanceTiles { get; set; }

	public int AutonomyStagingTimeoutTicks { get; set; }

	public int AutonomyStuckDetectionTicks { get; set; }

	public int AutonomyMaterializationMaxRadius { get; set; }

	public bool AutoConnectPlayer2OnLoad { get; set; }

	public bool EnablePlayerChatMenu { get; set; }

	public bool ShowPlayer2ConnectionHud { get; set; }

	public bool ShowDeveloperConsoleCommands { get; set; }

	public bool EnableTownSquareMagicianMinigame { get; set; }

	public int MaxChickenRacesPerDay { get; set; }

	public int MinBetAmount { get; set; }

	public int MaxBetAmount { get; set; }

	public string BoothTheme { get; set; }

	public int WorkRequestCooldownSeconds { get; set; }

	public int MaxUiGeneratedRequestsPerDay { get; set; }

	public int MaxOutstandingRequests { get; set; }

	public string Player2NpcRosterCsv { get; set; }

	public bool EnableCustomNpcFramework { get; set; }

	public bool EnableCustomNpcLoreInjection { get; set; }

	public bool EnableExternalNpcAutodiscovery { get; set; }

	public bool EnableExternalNpcAutoLore { get; set; }

	public bool EnableVanillaCanonLoreInjection { get; set; }

	public bool EnableStrictCustomNpcCanonValidation { get; set; }

	public string CustomNpcLoreLocaleOverride { get; set; }

	public bool LogCustomNpcPromptInjectionPreview { get; set; }

	public bool LogVanillaCanonLoreInjectionPreview { get; set; }

	public bool EnableLoveLanguageEngine { get; set; }

	public int LoveLanguageMaxFriendshipPointsPerChat { get; set; }

	public int LoveLanguageFriendshipDailyCap { get; set; }

	public bool EnablePortraitEmotionProfiles { get; set; }

	public bool PortraitProfileStrictMode { get; set; }

	public bool LogPortraitProfileResolution { get; set; }

	public ModConfig()
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		OpenBoardKey = (SButton)75;
		OpenNewspaperKey = (SButton)74;
		OpenRumorBoardKey = (SButton)76;
		OpenFarmhandBoardKey = (SButton)72;
		EnablePlayer2 = true;
		Player2ApiBaseUrl = "https://api.player2.game/v1";
		Player2LocalAuthBaseUrl = "http://localhost:4315/v1";
		Player2DeviceAuthBaseUrl = "https://api.player2.game/v1";
		Player2DeviceAuthTimeoutSeconds = 120;
		Player2BlockChatWhenLowJoules = true;
		Player2MinJoulesToChat = 5;
		Player2ConnectionMode = "web";
		Player2DesktopGameScoped = true;
		LlmProvider = "player2";
		OpenRouterApiKey = "";
		OpenRouterModel = "openrouter/free";
		OpenRouterBaseUrl = "https://openrouter.ai/api/v1";
		OpenRouterMaxRequestsPerMinute = 20;
		OpenRouterMaxRequestsPerDay = 250;
		EnableNewspaper = true;
		EnableLivingMarket = true;
		EnableRequestBoard = true;
		EnableFarmhands = true;
		EnableChickenRaces = true;
		EnableAmbientNpcConversations = true;
		ValleyButtonCorner = "top_left";
		PlayerAiPrompt = "";
		LocalLlmBaseUrl = "http://127.0.0.1:1234/v1";
		LocalLlmModel = "";
		StrictNpcTemplateValidation = false;
		EnableAmbientConsequencePipeline = true;
		AmbientRecordTownEventDailyCap = 2;
		EnableAmbientNpcMultiTurn = true;
		AmbientNpcConversationTurnDepth = 0;
		AmbientNpcConversationDailyLimit = 3;
		AmbientNpcPairCooldownDays = 2;
		EnableAmbientNpcOverhearMoments = true;
		AmbientNpcOverhearCadenceDays = 2;
		EnableAutonomousRoutines = true;
		ShowUnhiredFarmhandsAroundTown = false;
		AutonomyMaxBlocksPerDay = 2;
		AutonomyMaxHomeVisitsPerDay = 2;
		AutonomyMaxReplansPerBlock = 2;
		AutonomyLocationRevisitCooldownMinutes = 120;
		AutonomyNpcRevisitCooldownMinutes = 180;
		AutonomyMinEncounterIntervalMinutes = 8;
		AutonomyMaxEncountersPerNpcPerDay = 6;
		AutonomyEncounterScoreThreshold = 0.12f;
		AutonomyFaceToFaceEncounterChancePct = 20;
		PairEmotionMaxDeltaPerCommand = 5;
		PairEmotionMaxDeltaPerDayPerAxis = 15;
		BubbleMaxChars = 50;
		BubbleDurationMultiplier = 1.75f;
		BubbleMinDurationMs = 2000;
		BubbleMaxDurationMs = 5000;
		BubblePauseBetweenMs = 400;
		AutonomyMinimumConversationTurns = 4;
		AutonomyMaximumConversationTurns = 6;
		AutonomyRequireConversationClosing = true;
		AutonomyIntensityCozy = 0.6f;
		AutonomyIntensityStory = 1f;
		AutonomyIntensityChaos = 1.4f;
		EnableCrossMapAutonomy = true;
		AutonomyMaxTravelMinutesPerBlock = 60;
		AutonomyMaxWaitForTargetMinutes = 30;
		AutonomyCrossMapReplanLimit = 3;
		AutonomyPrivateVisitFallbackToPublic = true;
		AutonomyFaceToFaceDistanceTiles = 3;
		AutonomyStagingTimeoutTicks = 180;
		AutonomyStuckDetectionTicks = 120;
		AutonomyMaterializationMaxRadius = 5;
		AutoConnectPlayer2OnLoad = true;
		EnablePlayerChatMenu = true;
		ShowPlayer2ConnectionHud = true;
		ShowDeveloperConsoleCommands = false;
		EnableTownSquareMagicianMinigame = true;
		MaxChickenRacesPerDay = 5;
		MinBetAmount = 100;
		MaxBetAmount = 5000;
		BoothTheme = "vanilla";
		WorkRequestCooldownSeconds = 5;
		MaxUiGeneratedRequestsPerDay = 2;
		MaxOutstandingRequests = 6;
		Player2NpcRosterCsv = "Lewis,Pierre,Robin";
		EnableCustomNpcFramework = true;
		EnableCustomNpcLoreInjection = true;
		EnableExternalNpcAutodiscovery = true;
		EnableExternalNpcAutoLore = true;
		EnableVanillaCanonLoreInjection = true;
		EnableStrictCustomNpcCanonValidation = true;
		CustomNpcLoreLocaleOverride = string.Empty;
		LogCustomNpcPromptInjectionPreview = false;
		LogVanillaCanonLoreInjectionPreview = false;
		EnableLoveLanguageEngine = true;
		LoveLanguageMaxFriendshipPointsPerChat = 20;
		LoveLanguageFriendshipDailyCap = 40;
		EnablePortraitEmotionProfiles = true;
		PortraitProfileStrictMode = false;
		LogPortraitProfileResolution = false;
		base._002Ector();
	}
}
