using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class SpawnNpcTts
{
	[JsonPropertyName("speed")]
	public float Speed { get; set; } = 1f;

	[JsonPropertyName("audio_format")]
	public string AudioFormat { get; set; } = "mp3";
}
