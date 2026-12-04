using System.Collections.Generic;

namespace StardewLivingRPG.State;

public sealed class NewspaperState
{
	public List<NewspaperIssue> Issues { get; set; } = new List<NewspaperIssue>();

	public List<NewspaperArticle> Articles { get; set; } = new List<NewspaperArticle>();
}
