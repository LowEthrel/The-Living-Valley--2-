using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class SpawnNpcRequest
{
	[JsonPropertyName("short_name")]
	public string ShortName { get; set; } = "Lewis";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "Mayor Lewis";

	[JsonPropertyName("character_description")]
	public string CharacterDescription { get; set; } = "A pragmatic mayor focused on town stability and cooperation.";

	[JsonPropertyName("system_prompt")]
	public string SystemPrompt { get; set; } = "You are Mayor Lewis. Prioritize practical, cozy town-stabilizing advice and actions.";

	[JsonPropertyName("tts")]
	public SpawnNpcTts Tts { get; set; } = new SpawnNpcTts();

	[JsonPropertyName("keep_game_state")]
	public bool KeepGameState { get; set; } = true;

	[JsonPropertyName("commands")]
	public List<SpawnNpcCommand> Commands { get; set; } = new List<SpawnNpcCommand>();
}
