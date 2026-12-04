namespace StardewLivingRPG.Systems;

public static class ChatGestureCatalog
{
	public static readonly ChatGesture[] All = new ChatGesture[8]
	{
		new ChatGesture("wave", "hi", 17, "Wave", "waves", "happy"),
		new ChatGesture("smile", "happy", 0, "Smile", "smiles warmly", "happy"),
		new ChatGesture("laugh", "laugh", 15, "Laugh", "laughs", "happy"),
		new ChatGesture("nod", "yes", 12, "Nod", "nods", "content"),
		new ChatGesture("shake_head", "no", 13, "Shake head", "shakes their head"),
		new ChatGesture("blush", "blush", 10, "Blush", "blushes"),
		new ChatGesture("hug", "heart", 2, "Hug", "offers a hug"),
		new ChatGesture("surprised", "surprised", 16, "Look surprised", "looks surprised")
	};
}
