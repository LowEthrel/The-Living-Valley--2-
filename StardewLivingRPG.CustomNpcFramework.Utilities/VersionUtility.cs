using System;

namespace StardewLivingRPG.CustomNpcFramework.Utilities;

internal static class VersionUtility
{
	public static bool TryParse(string? value, out Version version)
	{
		version = new Version(0, 0, 0);
		if (string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		if (!Version.TryParse(value.Trim(), out Version result) || (object)result == null)
		{
			return false;
		}
		version = result;
		return true;
	}

	public static bool IsFrameworkVersionCompatible(string frameworkVersion, string minimumRequired)
	{
		if (!TryParse(frameworkVersion, out Version version))
		{
			return false;
		}
		if (!TryParse(minimumRequired, out Version version2))
		{
			return false;
		}
		return version >= version2;
	}
}
