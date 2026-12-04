using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewLivingRPG.Utils;

public static class CropSpriteHelper
{
	public static bool TryGetSpriteIndex(string cropName, out int index)
	{
		index = 0;
		string text = VanillaCropCatalog.NormalizeCropKey(cropName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (!VanillaCropCatalog.GetEntries().TryGetValue(text, out VanillaCropEntry value))
		{
			return false;
		}
		index = value.ObjectId;
		return true;
	}

	public static void DrawCropSprite(SpriteBatch b, string cropName, Vector2 position, float scale = 1f)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (TryGetSpriteIndex(cropName, out var index))
		{
			Rectangle sourceRectForStandardTileSheet = Game1.getSourceRectForStandardTileSheet(Game1.objectSpriteSheet, index, 16, 16);
			Rectangle val = new Rectangle((int)position.X, (int)position.Y, (int)(16f * scale), (int)(16f * scale));
			b.Draw(Game1.objectSpriteSheet, val, (Nullable)sourceRectForStandardTileSheet, Color.White, 0f, Vector2.Zero, (SpriteEffects)0, 0.85f);
		}
	}

	public static void DrawCropSpriteWithBorder(SpriteBatch b, string cropName, Vector2 position, float scale = 2f)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		float num = 16f * scale;
		Rectangle val = new Rectangle((int)position.X - 2, (int)position.Y - 2, (int)num + 4, (int)num + 4);
		b.Draw(Game1.staminaRect, val, new Color(120, 65, 34));
		Rectangle val2 = new Rectangle(val.X + 1, val.Y + 1, val.Width - 2, val.Height - 2);
		b.Draw(Game1.staminaRect, val2, new Color(170, 116, 70));
		Vector2 position2 = new Vector2(position.X, position.Y);
		DrawCropSprite(b, cropName, position2, scale);
	}
}
