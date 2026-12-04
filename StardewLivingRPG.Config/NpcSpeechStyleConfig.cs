using System;
using System.Collections.Generic;

namespace StardewLivingRPG.Config;

public sealed class NpcSpeechStyleConfig
{
	public string DefaultProfile { get; set; } = "Traditionalist";

	public int HighCharismaThreshold { get; set; } = 7;

	public int HighSocialThreshold { get; set; } = 7;

	public Dictionary<string, string> NpcProfiles { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static NpcSpeechStyleConfig CreateDefault()
	{
		return new NpcSpeechStyleConfig
		{
			NpcProfiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				["Lewis"] = "Professional",
				["Pierre"] = "Professional",
				["Robin"] = "Professional",
				["Clint"] = "Professional",
				["Gus"] = "Professional",
				["Willy"] = "Professional",
				["Caroline"] = "Traditionalist",
				["Evelyn"] = "Traditionalist",
				["George"] = "Traditionalist",
				["Jodi"] = "Traditionalist",
				["Kent"] = "Traditionalist",
				["Marnie"] = "Traditionalist",
				["Pam"] = "Traditionalist",
				["Penny"] = "Traditionalist",
				["Leah"] = "Traditionalist",
				["Demetrius"] = "Intellectual",
				["Harvey"] = "Intellectual",
				["Maru"] = "Intellectual",
				["Gunther"] = "Intellectual",
				["Wizard"] = "Intellectual",
				["Qi"] = "Intellectual",
				["Elliott"] = "Intellectual",
				["Abigail"] = "Enthusiast",
				["Alex"] = "Enthusiast",
				["Emily"] = "Enthusiast",
				["Haley"] = "Enthusiast",
				["Leo"] = "Enthusiast",
				["Sam"] = "Enthusiast",
				["Vincent"] = "Enthusiast",
				["Jas"] = "Enthusiast",
				["Sandy"] = "Enthusiast",
				["Linus"] = "Recluse",
				["Krobus"] = "Recluse",
				["Shane"] = "Recluse",
				["Dwarf"] = "Recluse",
				["Sebastian"] = "Recluse",
				["Marlon"] = "Recluse",
				["Gil"] = "Recluse",
				["Morris"] = "Professional"
			}
		};
	}
}
