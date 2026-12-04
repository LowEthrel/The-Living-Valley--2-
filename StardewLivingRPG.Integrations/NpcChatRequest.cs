using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class NpcChatRequest
{
	[JsonPropertyName("sender_name")]
	public string SenderName { get; set; } = "Player";

	[JsonPropertyName("sender_message")]
	public string SenderMessage { get; set; } = "Hello";

	[JsonPropertyName("game_state_info")]
	public string? GameStateInfo { get; set; }
}
