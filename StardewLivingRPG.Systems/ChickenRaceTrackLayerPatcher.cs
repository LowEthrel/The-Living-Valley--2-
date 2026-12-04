using System;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using xTile.Layers;
using xTile.ObjectModel;

namespace StardewLivingRPG.Systems;

internal static class ChickenRaceTrackLayerPatcher
{
	public static void Apply(string uniqueId, IMonitor monitor)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected Obj, but got Unknown
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Expected Obj, but got Unknown
		MethodInfo methodInfo = AccessTools.Method(typeof(Layer), "Draw", (Type[])null, (Type[])null);
		if (methodInfo == null)
		{
			monitor.Log("Failed to locate xTile Layer.Draw for the chicken race layer patch; racers will not be drawn on the track.", (LogLevel)4);
			return;
		}
		Harmony val = new Harmony(uniqueId);
		val.Patch((MethodBase)methodInfo, new HarmonyMethod(typeof(ChickenRaceTrackLayerPatcher), "LayerDrawPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
	}

	private static void LayerDrawPrefix(Layer __instance)
	{
		if (!(((Component)__instance).Id != "Buildings"))
		{
			ChickenRaceTrackService.Instance?.DrawRacers(Game1.spriteBatch);
		}
	}
}
