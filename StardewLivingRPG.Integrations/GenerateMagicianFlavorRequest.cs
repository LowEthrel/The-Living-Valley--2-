using System.Text.Json.Serialization;

namespace StardewLivingRPG.Integrations;

public sealed class GenerateMagicianFlavorRequest
{
	[JsonPropertyName("context")]
	public MagicianFlavorContext Context { get; set; } = new MagicianFlavorContext();
}
