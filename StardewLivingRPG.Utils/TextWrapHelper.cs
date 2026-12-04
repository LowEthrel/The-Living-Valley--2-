using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace StardewLivingRPG.Utils;

public static class TextWrapHelper
{
	public static string[] WrapText(SpriteFont font, string text, float maxWidth)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		if (font == null)
		{
			throw new ArgumentNullException("font");
		}
		if (string.IsNullOrWhiteSpace(text) || maxWidth <= 0f)
		{
			return new string[1] { text ?? string.Empty };
		}
		string[] array = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		List<string> list = new List<string>();
		string text2 = string.Empty;
		string[] array2 = array;
		foreach (string text3 in array2)
		{
			string text4 = (string.IsNullOrEmpty(text2) ? text3 : (text2 + " " + text3));
			if (font.MeasureString(text4).X <= maxWidth)
			{
				text2 = text4;
				continue;
			}
			if (!string.IsNullOrEmpty(text2))
			{
				list.Add(text2);
				text2 = string.Empty;
			}
			if (font.MeasureString(text3).X <= maxWidth)
			{
				text2 = text3;
				continue;
			}
			string text5 = string.Empty;
			string text6 = text3;
			for (int j = 0; j < text6.Length; j++)
			{
				char c = text6[j];
				string text7 = text5 + c;
				if (font.MeasureString(text7).X > maxWidth && text5.Length > 0)
				{
					list.Add(text5);
					text5 = c.ToString();
				}
				else
				{
					text5 = text7;
				}
			}
			text2 = text5;
		}
		if (!string.IsNullOrEmpty(text2))
		{
			list.Add(text2);
		}
		return (list.Count != 0) ? list.ToArray() : new string[1] { string.Empty };
	}
}
