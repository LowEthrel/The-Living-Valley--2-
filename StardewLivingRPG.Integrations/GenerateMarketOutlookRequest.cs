using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class GenerateMarketOutlookRequest
{
	[JsonPropertyName("short_name")]
	public string ShortName { get; set; } = "Editor";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "Town Editor";

	[JsonPropertyName("character_description")]
	public string CharacterDescription { get; set; } = "You write concise market outlook notes grounded in live town economy data.";

	[JsonPropertyName("system_prompt")]
	public string SystemPrompt { get; set; } = "Generate short market outlook lines for the town newspaper based only on the provided state.";

	[JsonPropertyName("keep_game_state")]
	public bool KeepGameState { get; set; } = false;

	[JsonPropertyName("context")]
	public MarketOutlookContext? Context { get; set; }
}
