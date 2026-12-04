using Microsoft.Xna.Framework.Graphics;

namespace StardewLivingRPG.UI;

internal readonly struct InputBoxTextLayout(SpriteFont font, string visibleText)
{
	public SpriteFont Font { get; } = font;

	public string VisibleText { get; } = visibleText ?? string.Empty;
}
