namespace StardewLivingRPG.UI;

public sealed class LlmProviderDraft
{
	public string Provider { get; set; } = "player2";

	public string OpenRouterApiKey { get; set; } = string.Empty;

	public string OpenRouterModel { get; set; } = string.Empty;

	public string LocalBaseUrl { get; set; } = string.Empty;

	public string LocalModel { get; set; } = string.Empty;
}
