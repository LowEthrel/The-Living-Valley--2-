using System;
using System.Reflection;
using HarmonyLib;
using StardewValley;

namespace StardewLivingRPG.Systems;

internal static class MarketSellPricePatcher
{
	public static void Apply(string uniqueId)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected Obj, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected Obj, but got Unknown
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Expected Obj, but got Unknown
		Harmony val = new Harmony(uniqueId);
		val.Patch((MethodBase)AccessTools.Method(typeof(Object), "salePrice", new Type[1] { typeof(bool) }, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(MarketSellPricePatcher), "ObjectSalePricePostfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
		val.Patch((MethodBase)AccessTools.Method(typeof(Object), "sellToStorePrice", new Type[1] { typeof(long) }, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(typeof(MarketSellPricePatcher), "ObjectSellToStorePricePostfix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null);
	}

	private static void ObjectSalePricePostfix(Object __instance, ref int __result)
	{
		if (ModEntry.Current != null)
		{
			__result = ModEntry.Current.ResolveAdjustedSellPrice(__instance, __result);
		}
	}

	private static void ObjectSellToStorePricePostfix(Object __instance, ref int __result)
	{
		if (ModEntry.Current != null)
		{
			__result = ModEntry.Current.ResolveAdjustedSellPrice(__instance, __result);
		}
	}
}
