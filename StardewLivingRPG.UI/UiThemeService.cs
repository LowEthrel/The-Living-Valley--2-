using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;

namespace StardewLivingRPG.UI;

public sealed class UiThemeService
{
	public static readonly string[] CanonicalThemes = new string[4] { "vanilla", "earthy", "pastel", "dark" };

	private static readonly Dictionary<string, string> LegacyThemes = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["booth"] = "earthy",
		["pink"] = "pastel",
		["lilac"] = "pastel"
	};

	private readonly IMonitor _monitor;

	private readonly IModContentHelper _content;

	private readonly IDataHelper _data;

	private readonly Func<string> _configuredTheme;

	private readonly Dictionary<string, BoothSkin> _skins = new Dictionary<string, BoothSkin>(StringComparer.Ordinal);

	private readonly HashSet<string> _warnedUnknownThemes = new HashSet<string>(StringComparer.Ordinal);

	public string CurrentTheme => Normalize(_configuredTheme());

	public UiThemeService(IMonitor monitor, IModContentHelper content, IDataHelper data, Func<string> configuredTheme)
	{
		_monitor = monitor;
		_content = content;
		_data = data;
		_configuredTheme = configuredTheme;
	}

	public string Normalize(string? theme)
	{
		string text = (theme ?? string.Empty).Trim().ToLowerInvariant();
		if (Array.IndexOf(CanonicalThemes, text) >= 0)
		{
			return text;
		}
		if (LegacyThemes.TryGetValue(text, out string value))
		{
			return value;
		}
		if (_warnedUnknownThemes.Add(text))
		{
			_monitor.Log("Unknown BoothTheme '" + theme + "'; falling back to 'vanilla'.", (LogLevel)3);
		}
		return "vanilla";
	}

	public BoothSkin GetSkin(string? theme = null)
	{
		return GetSkin(theme, "Booth");
	}

	public BoothSkin GetFarmhandSkin(string? theme = null)
	{
		return GetSkin(theme, "Farmhand");
	}

	public BoothSkin GetAuthSkin(string? theme = null)
	{
		return GetSkin(theme, "Auth");
	}

	public BoothSkin GetRequestSkin(string? theme = null)
	{
		return GetSkin(theme, "Request");
	}

	public BoothSkin GetNewsSkin(string? theme = null)
	{
		return GetSkin(theme, "News");
	}

	public BoothSkin GetMarketSkin(string? theme = null)
	{
		return GetSkin(theme, "Market");
	}

	public BoothSkin GetChatSkin(string? theme = null)
	{
		return GetSkin(theme, "Chat");
	}

	private BoothSkin GetSkin(string? theme, string partsPrefix)
	{
		string text = Normalize(theme ?? _configuredTheme());
		string key = partsPrefix + ":" + text;
		if (!_skins.TryGetValue(key, out BoothSkin value))
		{
			value = BoothSkin.LoadTheme(_content, _data, text, partsPrefix, _monitor);
			_skins[key] = value;
			_monitor.Log($"UI skin '{partsPrefix}' theme '{text}' loaded.", (LogLevel)1);
		}
		return value;
	}

	public Color CoreToken(string name)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return GetSkin().CoreColor(name);
	}

	public Color Semantic(string name)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return GetSkin().Theme(name);
	}
}
