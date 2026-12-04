using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class RewriteNewspaperEventArticleRequest
{
	[JsonPropertyName("short_name")]
	public string ShortName { get; set; } = "Editor";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "Town Editor";

	[JsonPropertyName("character_description")]
	public string CharacterDescription { get; set; } = "You rewrite town event briefs into immersive but factual newspaper prose.";

	[JsonPropertyName("system_prompt")]
	public string SystemPrompt { get; set; } = "Rewrite the provided event article for readability while preserving facts exactly.";

	[JsonPropertyName("keep_game_state")]
	public bool KeepGameState { get; set; } = false;

	[JsonPropertyName("context")]
	public NewspaperEventRewriteContext? Context { get; set; }
}
