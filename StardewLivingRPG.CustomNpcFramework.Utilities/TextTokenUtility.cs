using System;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace StardewLivingRPG.CustomNpcFramework.Utilities;

internal static class TextTokenUtility
{
	public static string NormalizeToken(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return string.Empty;
		}
		string input = raw.Trim().ToLowerInvariant().Replace(" ", "_", StringComparison.Ordinal)
			.Replace("-", "_", StringComparison.Ordinal)
			.Replace(".", string.Empty, StringComparison.Ordinal)
			.Replace("'", string.Empty, StringComparison.Ordinal);
		input = Regex.Replace(input, "[^a-z0-9_]+", string.Empty, RegexOptions.CultureInvariant);
		if (input.EndsWith("ies", StringComparison.Ordinal) && input.Length > 3)
		{
			string text = input;
			input = text.Substring(0, text.Length - 3) + "y";
		}
		else if (input.EndsWith("s", StringComparison.Ordinal) && input.Length > 3)
		{
			string text = input;
			input = text.Substring(0, text.Length - 1);
		}
		return input;
	}

	public static bool ContainsToken(string text, string target)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string text2 = NormalizeToken(target).Replace("_", " ", StringComparison.Ordinal);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return false;
		}
		string text3;
		if (!text2.EndsWith("y", StringComparison.Ordinal) || text2.Length <= 1)
		{
			text3 = "\\b" + Regex.Escape(text2) + "s?\\b";
		}
		else
		{
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(9, 2);
			defaultInterpolatedStringHandler.AppendLiteral("\\b(?:");
			defaultInterpolatedStringHandler.AppendFormatted(Regex.Escape(text2));
			defaultInterpolatedStringHandler.AppendLiteral("|");
			string text4 = text2;
			defaultInterpolatedStringHandler.AppendFormatted(Regex.Escape(text4.Substring(0, text4.Length - 1) + "ies"));
			defaultInterpolatedStringHandler.AppendLiteral(")\\b");
			text3 = defaultInterpolatedStringHandler.ToStringAndClear();
		}
		string pattern = text3;
		return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	public static string CompactWhitespace(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		return Regex.Replace(text.Trim(), "\\s+", " ", RegexOptions.CultureInvariant);
	}

	public static string TrimForPrompt(string? value, int maxLength)
	{
		string text = CompactWhitespace(value);
		if (text.Length <= maxLength)
		{
			return text;
		}
		return text.Substring(0, maxLength).TrimEnd();
	}
}
