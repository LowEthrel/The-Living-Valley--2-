using System;
using StardewModdingAPI;

namespace StardewLivingRPG.Config;

public sealed class SettingOption
{
	public string Id { get; init; } = string.Empty;

	public string SectionKey { get; init; } = string.Empty;

	public string SectionFallback { get; init; } = string.Empty;

	public string NameKey { get; init; } = string.Empty;

	public string NameFallback { get; init; } = string.Empty;

	public string TooltipKey { get; init; } = string.Empty;

	public string TooltipFallback { get; init; } = string.Empty;

	public Func<string>? SectionName { get; init; }

	public Func<string>? Name { get; init; }

	public Func<string>? Tooltip { get; init; }

	public SettingKind Kind { get; init; }

	public Func<ModConfig, bool>? GetBool { get; init; }

	public Action<ModConfig, bool>? SetBool { get; init; }

	public Func<ModConfig, float>? GetNumber { get; init; }

	public Action<ModConfig, float>? SetNumber { get; init; }

	public float Min { get; init; }

	public float Max { get; init; }

	public float Step { get; init; } = 1f;

	public Func<float, string>? FormatNumber { get; init; }

	public Func<ModConfig, string>? GetText { get; init; }

	public Action<ModConfig, string>? SetText { get; init; }

	public Func<string[]>? Choices { get; init; }

	public Func<string, string>? FormatChoice { get; init; }

	public bool MaskText { get; init; }

	public int MaxTextLength { get; init; } = 400;

	public Func<ModConfig, SButton>? GetKey { get; init; }

	public Action<ModConfig, SButton>? SetKey { get; init; }

	public Action? RunAction { get; init; }

	public Action<ModConfig>? ApplyToDraft { get; init; }

	public Action? AfterGmcmSet { get; init; }

	public bool ShowInSettingsMenu { get; init; } = true;

	public bool ShowInGmcm { get; init; } = true;

	public bool CopyValue(ModConfig from, ModConfig to)
	{
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		switch (Kind)
		{
		case SettingKind.Toggle:
			if (GetBool == null || SetBool == null)
			{
				break;
			}
			if (GetBool(from) == GetBool(to))
			{
				return false;
			}
			SetBool(to, GetBool(from));
			return true;
		case SettingKind.Number:
			if (GetNumber == null || SetNumber == null)
			{
				break;
			}
			if (Math.Abs(GetNumber(from) - GetNumber(to)) < 0.0001f)
			{
				return false;
			}
			SetNumber(to, GetNumber(from));
			return true;
		case SettingKind.Choice:
		case SettingKind.Text:
			if (GetText == null || SetText == null)
			{
				break;
			}
			if (string.Equals(GetText(from), GetText(to), StringComparison.Ordinal))
			{
				return false;
			}
			SetText(to, GetText(from));
			return true;
		case SettingKind.Keybind:
			if (GetKey == null || SetKey == null)
			{
				break;
			}
			if (GetKey(from) == GetKey(to))
			{
				return false;
			}
			SetKey(to, GetKey(from));
			return true;
		}
		return false;
	}
}
