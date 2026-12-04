using System;

namespace StardewLivingRPG.UI;

public sealed class ValleyHubTile
{
	public string NameKey { get; init; } = string.Empty;

	public string NameFallback { get; init; } = string.Empty;

	public PixelIcon Icon { get; init; } = PixelIcons.Gear;

	public Func<string> Hotkey { get; init; } = () => string.Empty;

	public Func<bool> HasNews { get; init; } = () => false;

	public Action Open { get; init; } = () =>
	{
	};
}
