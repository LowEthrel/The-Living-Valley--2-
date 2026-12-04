using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;
using StardewValley;

namespace StardewLivingRPG.Utils;

public static class QuestAccessHelper
{
	private static readonly HashSet<string> AlwaysAccessibleItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"wild_horseradish", "daffodil", "leek", "dandelion", "spice_berry", "sweet_pea", "grape", "blackberry", "hazelnut", "winter_root",
		"crystal_fruit", "snow_yam", "crocus", "holly", "anchovy", "sardine", "herring", "sunfish", "smallmouth_bass", "carp",
		"bream", "chub", "tuna", "red_mullet", "tilapia", "salmon", "walleye", "squid", "egg", "large_egg",
		"brown_egg", "large_brown_egg", "duck_egg", "void_egg", "milk", "large_milk", "goat_milk", "large_goat_milk", "stone", "copper_ore",
		"iron_ore", "gold_ore", "iridium_ore", "coal", "quartz", "refined_quartz", "earth_crystal", "frozen_tear", "fire_quartz", "amethyst",
		"topaz", "jade", "aquamarine", "ruby", "emerald", "diamond", "wood", "hardwood", "fiber", "sap",
		"clay"
	};

	private static readonly Dictionary<string, HashSet<string>> SeasonalItems = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
	{
		["spring"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "parsnip", "potato", "cauliflower", "green_bean", "kale", "garlic", "strawberry", "rhubarb" },
		["summer"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "blueberry", "melon", "tomato", "corn", "hot_pepper", "radish", "wheat", "hops" },
		["fall"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "pumpkin", "cranberry", "corn", "wheat", "eggplant", "yam", "bok_choy", "beet", "amaranth", "artichoke" },
		["winter"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	};

	private static readonly HashSet<string> DesertItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "coconut", "cactus_fruit" };

	public static HashSet<string> GetAccessibleSupplyItems(SaveState state)
	{
		HashSet<string> hashSet = new HashSet<string>(AlwaysAccessibleItems, StringComparer.OrdinalIgnoreCase);
		string key = NormalizeToken(state.Calendar.Season);
		if (SeasonalItems.TryGetValue(key, out HashSet<string> value))
		{
			hashSet.UnionWith(value);
		}
		if (IsDesertUnlocked())
		{
			hashSet.UnionWith(DesertItems);
		}
		foreach (string key2 in VanillaCropCatalog.GetEntries().Keys)
		{
			string text = NormalizeToken(key2);
			if (IsLikelyAccessibleNow(text, state))
			{
				hashSet.Add(text);
			}
		}
		foreach (string key3 in state.Economy.Crops.Keys)
		{
			string text2 = NormalizeToken(key3);
			if (IsLikelyAccessibleNow(text2, state))
			{
				hashSet.Add(text2);
			}
		}
		return hashSet;
	}

	public static bool IsLikelyAccessibleNow(string? rawItemKey, SaveState state)
	{
		string text = NormalizeToken(rawItemKey);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (AlwaysAccessibleItems.Contains(text))
		{
			return true;
		}
		if (DesertItems.Contains(text))
		{
			return IsDesertUnlocked();
		}
		string key = NormalizeToken(state.Calendar.Season);
		HashSet<string> value;
		return SeasonalItems.TryGetValue(key, out value) && value.Contains(text);
	}

	private static bool IsDesertUnlocked()
	{
		return HasMailFlag("ccVault") || HasMailFlag("jojaVault") || HasMailFlag("bus_repaired");
	}

	private static bool HasMailFlag(string flag)
	{
		Farmer player = Game1.player;
		int result;
		if (player == null || !((IEnumerable<string>)player.mailReceived).Contains(flag, StringComparer.OrdinalIgnoreCase))
		{
			Farmer masterPlayer = Game1.MasterPlayer;
			result = ((masterPlayer != null && ((IEnumerable<string>)masterPlayer.mailReceived).Contains(flag, StringComparer.OrdinalIgnoreCase)) ? 1 : 0);
		}
		else
		{
			result = 1;
		}
		return (byte)result != 0;
	}

	private static string NormalizeToken(string? raw)
	{
		return VanillaCropCatalog.NormalizeCropKey(raw);
	}
}
