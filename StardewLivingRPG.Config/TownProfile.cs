using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewLivingRPG.Config;

public sealed class TownProfile
{
	public string Id { get; init; } = "pelican";

	public string CanonTown { get; init; } = "Pelican Town";

	public string NewspaperTitle { get; init; } = "The Pelican Times";

	public string MarketBoardTitle { get; init; } = "Pelican Market Board";

	public string NewspaperEditorName { get; init; } = "Pelican Times Editor";

	public string NewspaperDeskName { get; init; } = "Pelican Times Desk";

	public IReadOnlyList<string> EditorSourceAliases { get; init; } = Array.Empty<string>();

	public bool IsEditorSource(string? sourceNpc)
	{
		string source = (sourceNpc ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(source))
		{
			return false;
		}
		if (source.Equals(NewspaperEditorName, StringComparison.OrdinalIgnoreCase) || source.Equals(NewspaperTitle, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return EditorSourceAliases.Any((string alias) => source.Equals(alias, StringComparison.OrdinalIgnoreCase));
	}
}
