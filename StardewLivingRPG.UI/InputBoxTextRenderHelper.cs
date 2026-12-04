using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewLivingRPG.UI;

internal static class InputBoxTextRenderHelper
{
	private const ushort PrimaryLangChinese = 4;

	private const ushort PrimaryLangJapanese = 17;

	private const ushort PrimaryLangKorean = 18;

	private static SpriteFont? _japaneseSmallFont;

	private static SpriteFont? _koreanSmallFont;

	private static SpriteFont? _chineseSmallFont;

	public static InputBoxTextLayout CreateLayout(string? text, float availableWidth)
	{
		SpriteFont font = ResolveFont(text);
		string visibleText = TrimToTrailingWidth(font, text ?? string.Empty, availableWidth);
		return new InputBoxTextLayout(font, visibleText);
	}

	private static SpriteFont ResolveFont(string? text)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Invalid comparison between Unknown and I4
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Invalid comparison between Unknown and I4
		if (string.IsNullOrEmpty(text))
		{
			return Game1.smallFont;
		}
		if (ContainsHangul(text))
		{
			return GetKoreanFont();
		}
		if (ContainsJapaneseKana(text))
		{
			return GetJapaneseFont();
		}
		if (ContainsHan(text))
		{
			LanguageCode val = ResolvePreferredHanLanguage();
			if (1 == 0)
			{
			}
			SpriteFont result;
			if ((int)val == 3)
			{
				result = GetChineseFont();
			}
			else
			{
				result = (((int)val != 9) ? GetJapaneseFont() : GetKoreanFont());
			}
			if (1 == 0)
			{
			}
			return result;
		}
		return Game1.smallFont;
	}

	private static LanguageCode ResolvePreferredHanLanguage()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Invalid comparison between Unknown and I4
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Invalid comparison between Unknown and I4
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Invalid comparison between Unknown and I4
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		Nullable val = TryGetWindowsKeyboardLanguage();
		if (val.HasValue)
		{
			return val.Value;
		}
		LanguageCode currentLanguageCode = LocalizedContentManager.CurrentLanguageCode;
		if (1 == 0)
		{
		}
		LanguageCode result;
		if ((int)currentLanguageCode == 1)
		{
			result = (LanguageCode)1;
		}
		else if ((int)currentLanguageCode == 3)
		{
			result = (LanguageCode)3;
		}
		else
		{
			result = (((int)currentLanguageCode != 9) ? ((LanguageCode)1) : ((LanguageCode)9));
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static Nullable TryGetWindowsKeyboardLanguage()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return null;
		}
		try
		{
			IntPtr keyboardLayout = GetKeyboardLayout(0u);
			ushort num = (ushort)((long)keyboardLayout & 0xFFFF);
			ushort num2 = (ushort)(num & 0x3FF);
			if (1 == 0)
			{
			}
			Nullable result = num2 switch
			{
				17 => (Nullable)(LanguageCode)1, 
				18 => (LanguageCode)9, 
				4 => (LanguageCode)3, 
				_ => null, 
			};
			if (1 == 0)
			{
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	private static SpriteFont GetJapaneseFont()
	{
		if (_japaneseSmallFont == null)
		{
			_japaneseSmallFont = LoadSmallFont((LanguageCode)1);
		}
		return _japaneseSmallFont;
	}

	private static SpriteFont GetKoreanFont()
	{
		if (_koreanSmallFont == null)
		{
			_koreanSmallFont = LoadSmallFont((LanguageCode)9);
		}
		return _koreanSmallFont;
	}

	private static SpriteFont GetChineseFont()
	{
		if (_chineseSmallFont == null)
		{
			_chineseSmallFont = LoadSmallFont((LanguageCode)3);
		}
		return _chineseSmallFont;
	}

	private static SpriteFont LoadSmallFont(LanguageCode language)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			return Game1.content.Load<SpriteFont>("Fonts/SmallFont", language);
		}
		catch
		{
			return Game1.smallFont;
		}
	}

	private static string TrimToTrailingWidth(SpriteFont font, string text, float availableWidth)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(text) || availableWidth <= 0f)
		{
			return string.Empty;
		}
		if (font.MeasureString(text).X <= availableWidth)
		{
			return text;
		}
		string text2 = text;
		while (text2.Length > 0 && font.MeasureString(text2).X > availableWidth)
		{
			string text3 = text2;
			text2 = text3.Substring(1, text3.Length - 1);
		}
		return text2;
	}

	private static bool ContainsJapaneseKana(string text)
	{
		foreach (char c in text)
		{
			if ((c >= '\u3040' && c <= 'ゟ') || (c >= '゠' && c <= 'ヿ') || (c >= 'ㇰ' && c <= 'ㇿ') || (c >= 'ｦ' && c <= 'ﾝ'))
			{
				return true;
			}
		}
		return false;
	}

	private static bool ContainsHangul(string text)
	{
		foreach (char c in text)
		{
			if ((c >= 'ᄀ' && c <= 'ᇿ') || (c >= '\u3130' && c <= '\u318f') || (c >= '가' && c <= '\ud7af'))
			{
				return true;
			}
		}
		return false;
	}

	private static bool ContainsHan(string text)
	{
		foreach (char c in text)
		{
			if ((c >= '㐀' && c <= '䶿') || (c >= '一' && c <= '鿿') || (c >= '豈' && c <= '\ufaff'))
			{
				return true;
			}
		}
		return false;
	}

	[DllImport("user32.dll")]
	private static extern IntPtr GetKeyboardLayout(uint idThread);
}
