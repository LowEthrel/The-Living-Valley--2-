using StardewLivingRPG.Utils;

namespace StardewLivingRPG.Systems;

public sealed record ChatGesture(string Id, string FarmerEmote, int EmoteMenuIconIndex, string DefaultLabel, string DefaultAction, string MirroredEmotion = "")
{
	public string Label => I18n.Get("npc_chat.gesture." + Id + ".label", DefaultLabel);

	public string ActionText => I18n.Get("npc_chat.gesture." + Id + ".action", DefaultAction);
}
