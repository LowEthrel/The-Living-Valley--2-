using System.Text;

namespace StardewLivingRPG.Utils;

public static class SkinTextSanitizer
{
	public static string Sanitize(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text ?? string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		foreach (char c in text)
		{
			switch (c)
			{
			case '–':
			case '—':
				stringBuilder.Append('-');
				continue;
			case '…':
				stringBuilder.Append("...");
				continue;
			case '←':
			case '↑':
			case '→':
			case '↓':
			case '↗':
			case '↘':
			case '▲':
			case '▼':
				continue;
			}
			if (c < '─' || IsCjkOrCyrillic(c))
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool IsCjkOrCyrillic(char ch)
	{
		if (ch >= 'Ѐ' && ch <= 'ӿ')
		{
			return true;
		}
		if (ch >= 'ᄀ' && ch <= 'ᇿ')
		{
			return true;
		}
		if (ch >= '⺀' && ch <= '鿿')
		{
			return true;
		}
		if (ch >= '가' && ch <= '\ud7af')
		{
			return true;
		}
		if (ch >= '豈' && ch <= '\ufaff')
		{
			return true;
		}
		return ch >= '\uff00' && ch <= '\uffef';
	}
}
