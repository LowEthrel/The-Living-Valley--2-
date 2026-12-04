using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

internal static class NpcPairEmotionEntryExtensions
{
	public static int FriendshipLikeValue(this NpcPairEmotionEntry entry)
	{
		int num = (entry.EmotionAxes.TryGetValue("friendship", out var value) ? value : 0);
		int num2 = (entry.EmotionAxes.TryGetValue("trust", out var value2) ? value2 : 0);
		return num + num2;
	}
}
