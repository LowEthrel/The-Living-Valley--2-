using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewLivingRPG.UI;

public sealed class PixelIcon
{
	public string[] Rows { get; }

	public IReadOnlyDictionary<char, Color> Palette { get; }

	public int Size => Rows.Length;

	public int Width => (Rows.Length != 0) ? Rows[0].Length : 0;

	public PixelIcon(string[] rows, IReadOnlyDictionary<char, Color> palette)
	{
		Rows = rows;
		Palette = palette;
	}

	public void Draw(SpriteBatch b, int x, int y, int pixelSize, float alpha = 1f)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < Rows.Length; i++)
		{
			string text = Rows[i];
			for (int j = 0; j < text.Length; j++)
			{
				if (Palette.TryGetValue(text[j], out var value))
				{
					b.Draw(Game1.staminaRect, new Rectangle(x + j * pixelSize, y + i * pixelSize, pixelSize, pixelSize), value * alpha);
				}
			}
		}
	}

	public void DrawMask(SpriteBatch b, int x, int y, int pixelSize, Color color)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < Rows.Length; i++)
		{
			string text = Rows[i];
			for (int j = 0; j < text.Length; j++)
			{
				if (Palette.ContainsKey(text[j]))
				{
					b.Draw(Game1.staminaRect, new Rectangle(x + j * pixelSize, y + i * pixelSize, pixelSize, pixelSize), color);
				}
			}
		}
	}
}
