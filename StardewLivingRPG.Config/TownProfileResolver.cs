using System;

namespace StardewLivingRPG.Config;

public static class TownProfileResolver
{
	private static readonly TownProfile PelicanProfile = new TownProfile
	{
		Id = "pelican",
		CanonTown = "Pelican Town",
		NewspaperTitle = "The Pelican Times",
		MarketBoardTitle = "Pelican Market Board",
		NewspaperEditorName = "Pelican Times Editor",
		NewspaperDeskName = "Pelican Times Desk",
		EditorSourceAliases = new string[5] { "Pelican Times Editor", "Editor", "Town Reporter", "Town Report", "The Pelican Times" }
	};

	private static readonly TownProfile RidgesideProfile = new TownProfile
	{
		Id = "ridgeside",
		CanonTown = "Ridgeside Village",
		NewspaperTitle = "The Ridgeside Register",
		MarketBoardTitle = "Ridgeside Market Board",
		NewspaperEditorName = "Ridgeside Register Editor",
		NewspaperDeskName = "Ridgeside News Desk",
		EditorSourceAliases = new string[5] { "Ridgeside Register Editor", "Editor", "Town Reporter", "Town Report", "The Ridgeside Register" }
	};

	public static TownProfile ResolveForLocation(string? locationName)
	{
		return IsRidgesideLocation(locationName) ? RidgesideProfile : PelicanProfile;
	}

	public static bool IsRidgesideLocation(string? locationName)
	{
		string text = (locationName ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return text.StartsWith("Custom_Ridgeside_", StringComparison.OrdinalIgnoreCase) || text.Contains("Ridgeside", StringComparison.OrdinalIgnoreCase);
	}
}
