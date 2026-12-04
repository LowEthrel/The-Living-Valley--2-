using System;
using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class SocialState
{
	public Dictionary<string, InterestState> Interests { get; set; } = new Dictionary<string, InterestState>();

	public Dictionary<string, int> NpcReputation { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, RelationshipState> NpcRelationships { get; set; } = new Dictionary<string, RelationshipState>();

	public Dictionary<string, NpcPairEmotionEntry> PairEmotions { get; set; } = new Dictionary<string, NpcPairEmotionEntry>(StringComparer.OrdinalIgnoreCase);

	public TownSentimentState TownSentiment { get; set; } = new TownSentimentState();

	public Dictionary<string, int> InterestSkillXp { get; set; } = new Dictionary<string, int>();
}
