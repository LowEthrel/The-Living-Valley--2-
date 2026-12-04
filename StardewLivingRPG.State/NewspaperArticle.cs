namespace StardewLivingRPG.State;

public class NewspaperArticle
{
	public string Title { get; set; } = string.Empty;

	public string Content { get; set; } = string.Empty;

	public string Category { get; set; } = string.Empty;

	public string SourceNpc { get; set; } = string.Empty;

	public bool IsNpcPublished { get; set; }

	public bool IsOpinion { get; set; }

	public string StoryKind { get; set; } = string.Empty;

	public int Day { get; set; }

	public int ExpirationDay { get; set; }
}
