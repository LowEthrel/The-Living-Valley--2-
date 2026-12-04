using System;
using System.Collections.Generic;
using StardewLivingRPG.Config;

namespace StardewLivingRPG.Systems;

public sealed class NpcSpeechStyleService
{
	private readonly NpcVerbalProfile _defaultProfile;

	private readonly int _highCharismaThreshold;

	private readonly int _highSocialThreshold;

	private readonly Dictionary<string, NpcVerbalProfile> _profileByNpc;

	public NpcSpeechStyleService(NpcSpeechStyleConfig? config = null)
	{
		NpcSpeechStyleConfig npcSpeechStyleConfig = config ?? NpcSpeechStyleConfig.CreateDefault();
		_defaultProfile = ParseProfile(npcSpeechStyleConfig.DefaultProfile, NpcVerbalProfile.Traditionalist);
		_highCharismaThreshold = Math.Max(0, npcSpeechStyleConfig.HighCharismaThreshold);
		_highSocialThreshold = Math.Max(0, npcSpeechStyleConfig.HighSocialThreshold);
		_profileByNpc = new Dictionary<string, NpcVerbalProfile>(StringComparer.OrdinalIgnoreCase);
		if (npcSpeechStyleConfig.NpcProfiles == null)
		{
			return;
		}
		foreach (var (text3, value) in npcSpeechStyleConfig.NpcProfiles)
		{
			if (!string.IsNullOrWhiteSpace(text3))
			{
				_profileByNpc[text3] = ParseProfile(value, _defaultProfile);
			}
		}
	}

	public string BuildPromptBlock(string? npcName, int heartLevel, bool isRaining, int charismaStat, int socialStat)
	{
		NpcVerbalProfile npcVerbalProfile = ResolveProfile(npcName);
		if (1 == 0)
		{
		}
		string text;
		if (heartLevel <= 2)
		{
			text = "default";
		}
		else
		{
			text = ((heartLevel < 6) ? "steady" : "softened");
		}
		if (1 == 0)
		{
		}
		string text2 = text;
		bool flag = isRaining;
		bool flag2 = flag;
		if (flag2)
		{
			bool flag3 = (uint)npcVerbalProfile <= 1u;
			flag2 = flag3;
		}
		bool flag4 = flag2;
		bool flag5 = charismaStat >= _highCharismaThreshold || socialStat >= _highSocialThreshold;
		string text3;
		if (flag5)
		{
			if (heartLevel >= 6)
			{
				text3 = "Neighbor";
			}
			else
			{
				text3 = ((heartLevel <= 2) ? "Stranger" : "Farmer");
			}
		}
		else
		{
			text3 = "Farmer";
		}
		if (1 == 0)
		{
		}
		text = npcVerbalProfile switch
		{
			NpcVerbalProfile.Intellectual => "Do not use contractions.", 
			NpcVerbalProfile.Traditionalist => "Use contractions naturally.", 
			_ => "Use natural contractions unless tone requires otherwise.", 
		};
		if (1 == 0)
		{
		}
		string text4 = text;
		if (1 == 0)
		{
		}
		text = npcVerbalProfile switch
		{
			NpcVerbalProfile.Professional => "Syntax: efficient and cost-aware; Vocabulary: inventory, turnaround, quality; Punctuation: use semicolons for compact lists.", 
			NpcVerbalProfile.Traditionalist => "Syntax: slower communal pace; Vocabulary: folks, season, the old [thing]; Punctuation: occasional question tags like '...eh?' or '...right?'.", 
			NpcVerbalProfile.Intellectual => "Syntax: precise and analytical; Vocabulary: hypothetical, profound, observation; Punctuation: disciplined comma usage.", 
			NpcVerbalProfile.Enthusiast => "Syntax: energetic and fast; Vocabulary: did you see, incredible, look; Punctuation: enthusiastic exclamation marks.", 
			NpcVerbalProfile.Recluse => "Syntax: clipped and guarded; Vocabulary: whatever, fine, busy; Punctuation: use ellipses for pauses and distance.", 
			_ => "Syntax: grounded village speech.", 
		};
		if (1 == 0)
		{
		}
		string text5 = text;
		if (1 == 0)
		{
		}
		if (text2 == "default")
		{
			text = "Keep the profile at full intensity for 0-2 hearts.";
		}
		else
		{
			text = ((!(text2 == "softened")) ? "Maintain balanced profile intensity for 3-5 hearts." : "Soften rough edges for 6+ hearts while preserving identity cues.");
		}
		if (1 == 0)
		{
		}
		string text6 = text;
		string text7 = (flag4 ? "RAIN_MODIFIER: Mention rain-linked practical discomforts (e.g., damp joints, leaks, muddy chores) in-character when relevant." : string.Empty);
		string text8 = (flag5 ? ("REPUTATION_MODIFIER: Address player with honorific '" + text3 + "' at least once when natural.") : string.Empty);
		if (1 == 0)
		{
		}
		if (heartLevel <= 2)
		{
			text = "RELATIONSHIP_RULE: Keep tone reserved, brief, and slightly guarded. Use at most one short sentence unless the player asks a direct follow-up. Do not use affectionate, flirty, or over-familiar language, excitement, invitations, or pet names/endearments.";
		}
		else
		{
			text = ((heartLevel < 6) ? "RELATIONSHIP_RULE: Keep tone neutral-friendly without intimate language." : "RELATIONSHIP_RULE: Warmth is allowed, but stay natural and in-character for this NPC.");
		}
		if (1 == 0)
		{
		}
		string text9 = text;
		return string.Join(" ", $"SPEECH_PROFILE: {npcVerbalProfile}.", $"HEART_CONTEXT: {heartLevel} hearts ({text2}).", $"RPG_STATS: Charisma={charismaStat}, Social={socialStat}.", "STYLE_RULES: " + text5, "WARMTH_RULE: " + text6, "CONTRACTION_RULE: " + text4, text9, text7, text8).Trim();
	}

	public NpcVerbalProfile GetProfile(string? npcName)
	{
		return ResolveProfile(npcName);
	}

	public NpcAmbientBehaviorWeights GetAmbientBehaviorWeights(string? npcName)
	{
		NpcVerbalProfile npcVerbalProfile = ResolveProfile(npcName);
		if (1 == 0)
		{
		}
		NpcAmbientBehaviorWeights result = npcVerbalProfile switch
		{
			NpcVerbalProfile.Professional => new NpcAmbientBehaviorWeights
			{
				Archetype = "merchant",
				EventWeight = 3,
				MemoryWeight = 2,
				PublishWeight = 3
			}, 
			NpcVerbalProfile.Traditionalist => new NpcAmbientBehaviorWeights
			{
				Archetype = "civic",
				EventWeight = 3,
				MemoryWeight = 2,
				PublishWeight = 2
			}, 
			NpcVerbalProfile.Intellectual => new NpcAmbientBehaviorWeights
			{
				Archetype = "analyst",
				EventWeight = 4,
				MemoryWeight = 2,
				PublishWeight = 1
			}, 
			NpcVerbalProfile.Enthusiast => new NpcAmbientBehaviorWeights
			{
				Archetype = "enthusiast",
				EventWeight = 2,
				MemoryWeight = 1,
				PublishWeight = 4
			}, 
			NpcVerbalProfile.Recluse => new NpcAmbientBehaviorWeights
			{
				Archetype = "recluse",
				EventWeight = 2,
				MemoryWeight = 3,
				PublishWeight = 1
			}, 
			_ => new NpcAmbientBehaviorWeights(), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private NpcVerbalProfile ResolveProfile(string? npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return _defaultProfile;
		}
		NpcVerbalProfile value;
		return _profileByNpc.TryGetValue(npcName, out value) ? value : _defaultProfile;
	}

	private static NpcVerbalProfile ParseProfile(string? value, NpcVerbalProfile fallback)
	{
		if (!string.IsNullOrWhiteSpace(value) && Enum.TryParse<NpcVerbalProfile>(value, ignoreCase: true, out var result))
		{
			return result;
		}
		return fallback;
	}
}
