using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class GenerateArticlesRequest
{
	[JsonPropertyName("short_name")]
	public string ShortName { get; set; } = "Editor";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "Newspaper Editor";

	[JsonPropertyName("character_description")]
	public string CharacterDescription { get; set; } = "You are the newspaper editor for the town paper. Generate seasonal filler articles based on game progress.";

	[JsonPropertyName("system_prompt")]
	public string SystemPrompt { get; set; } = "You are the newspaper editor. Generate 1-2 short newspaper articles (title + 2-3 sentences) based on the current game state.";

	[JsonPropertyName("commands")]
	public List<SpawnNpcCommand> Commands { get; set; } = new List<SpawnNpcCommand>();

	[JsonPropertyName("keep_game_state")]
	public bool KeepGameState { get; set; } = false;

	[JsonPropertyName("context")]
	public ArticleGenerationContext? Context { get; set; }
}
