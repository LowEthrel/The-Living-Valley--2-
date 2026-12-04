namespace StardewLivingRPG.UI;

public sealed record LlmProviderTestResult(bool Success, string Message, string? DetectedModel = null);
