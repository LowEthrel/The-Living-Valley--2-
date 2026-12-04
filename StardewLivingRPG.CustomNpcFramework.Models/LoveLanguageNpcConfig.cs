using System.Collections.Generic;

namespace StardewLivingRPG.CustomNpcFramework.Models;

public sealed class LoveLanguageNpcConfig
{
	public string Mechanic { get; set; } = "LoveLanguageEngine";

	public string Version { get; set; } = "1.0.0";

	public string StateKey { get; set; } = string.Empty;

	public List<string> ProfileAxes { get; set; } = new List<string>();

	public LoveLanguageOutputContract LLMOutputContract { get; set; } = new LoveLanguageOutputContract();

	public LoveLanguageMicroDateWhitelist MicroDateWhitelist { get; set; } = new LoveLanguageMicroDateWhitelist();

	public List<string> FallbackTopics { get; set; } = new List<string>();
}
