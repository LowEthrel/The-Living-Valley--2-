using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class EconomyService
{
	private const int OversupplyMinVolume = 100;

	private const float UndersoldVolumeShare = 0.25f;

	public void EnsureInitialized(EconomyState economy)
	{
		foreach (var (key, vanillaCropEntry2) in VanillaCropCatalog.GetEntries())
		{
			if (!economy.Crops.ContainsKey(key))
			{
				int num = Math.Max(1, vanillaCropEntry2.BasePrice);
				economy.Crops[key] = new CropEconomyEntry
				{
					BasePrice = num,
					PriceToday = num,
					PriceYesterday = num,
					DemandFactor = 1f,
					SupplyPressureFactor = 1f,
					SentimentFactor = 1f,
					TrendEma = 0f
				};
			}
		}
	}

	public void IngestSales(EconomyState economy, Dictionary<string, int> soldToday)
	{
		foreach (var (key, val) in soldToday)
		{
			if (economy.Crops.TryGetValue(key, out CropEconomyEntry value))
			{
				value.RollingSellVolume7D += Math.Max(0, val);
			}
		}
	}

	public void RunDailyPricing(SaveState state)
	{
		EnsureInitialized(state.Economy);
		state.Economy.MarketEvents.RemoveAll((MarketEventEntry ev) => ev.EndDay < state.Calendar.Day);
		Dictionary<string, float> dictionary = (from ev in state.Economy.MarketEvents
			where ev.StartDay <= state.Calendar.Day && state.Calendar.Day <= ev.EndDay
			group ev by (ev.Crop ?? string.Empty).Trim().ToLowerInvariant()).ToDictionary((IGrouping<string, MarketEventEntry> g) => g.Key, (IGrouping<string, MarketEventEntry> g) => Clamp(g.Sum((MarketEventEntry ev) => ev.DeltaPct), -0.25f, 0.25f), StringComparer.OrdinalIgnoreCase);
		int maxVolume = state.Economy.Crops.Values.Max((CropEconomyEntry c) => c.RollingSellVolume7D);
		HashSet<string> hashSet = (from kv in state.Economy.Crops
			where kv.Value.RollingSellVolume7D == maxVolume && maxVolume >= 100
			select kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
		foreach (var (text2, cropEconomyEntry2) in state.Economy.Crops)
		{
			cropEconomyEntry2.PriceYesterday = cropEconomyEntry2.PriceToday;
			float num = (float)cropEconomyEntry2.RollingSellVolume7D / 250f;
			float num2 = MathF.Min(0.18f, num * 0.02f);
			cropEconomyEntry2.SupplyPressureFactor = 1f - num2;
			cropEconomyEntry2.DemandFactor = ComputeSeasonalDemand(state.Calendar.Season, text2);
			cropEconomyEntry2.SentimentFactor = 1f + Clamp((float)state.Social.TownSentiment.Economy / 1000f, -0.08f, 0.08f);
			cropEconomyEntry2.ScarcityBonus = ((hashSet.Count > 0 && !hashSet.Contains(text2) && (float)cropEconomyEntry2.RollingSellVolume7D < (float)maxVolume * 0.25f) ? 0.04f : 0f);
			float num3 = (float)cropEconomyEntry2.BasePrice * cropEconomyEntry2.DemandFactor * cropEconomyEntry2.SupplyPressureFactor * cropEconomyEntry2.SentimentFactor * (1f + cropEconomyEntry2.ScarcityBonus);
			if (dictionary.TryGetValue(text2, out var value))
			{
				num3 *= 1f + value;
			}
			float min = (float)cropEconomyEntry2.BasePrice * state.Config.PriceFloorPct;
			float max = (float)cropEconomyEntry2.BasePrice * state.Config.PriceCeilingPct;
			float max2 = (float)cropEconomyEntry2.PriceYesterday * (1f + state.Config.DailyPriceDeltaCapPct);
			float min2 = (float)cropEconomyEntry2.PriceYesterday * (1f - state.Config.DailyPriceDeltaCapPct);
			float value2 = Clamp(num3, min2, max2);
			cropEconomyEntry2.PriceToday = (int)MathF.Round(Clamp(value2, min, max));
			cropEconomyEntry2.PriceHistory7D.Add(cropEconomyEntry2.PriceToday);
			if (cropEconomyEntry2.PriceHistory7D.Count > 7)
			{
				cropEconomyEntry2.PriceHistory7D.RemoveAt(0);
			}
			float num4 = ((cropEconomyEntry2.PriceYesterday == 0) ? 0f : ((float)(cropEconomyEntry2.PriceToday - cropEconomyEntry2.PriceYesterday) / (float)cropEconomyEntry2.PriceYesterday));
			cropEconomyEntry2.TrendEma = cropEconomyEntry2.TrendEma * 0.7f + num4 * 0.3f;
			cropEconomyEntry2.RollingSellVolume7D = (int)MathF.Floor((float)cropEconomyEntry2.RollingSellVolume7D * 0.86f);
		}
	}

	public bool TryNormalizeCropKey(string rawName, out string cropKey)
	{
		cropKey = string.Empty;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return false;
		}
		IReadOnlyDictionary<string, VanillaCropEntry> entries = VanillaCropCatalog.GetEntries();
		string text = VanillaCropCatalog.NormalizeCropKey(rawName);
		if (entries.ContainsKey(text))
		{
			cropKey = text;
			return true;
		}
		if (text.EndsWith("ies", StringComparison.Ordinal) && text.Length > 3)
		{
			string text2 = text;
			string text3 = text2.Substring(0, text2.Length - 3) + "y";
			if (entries.ContainsKey(text3))
			{
				cropKey = text3;
				return true;
			}
		}
		if (text.EndsWith("s", StringComparison.Ordinal) && text.Length > 1)
		{
			string text2 = text;
			string text4 = text2.Substring(0, text2.Length - 1);
			if (entries.ContainsKey(text4))
			{
				cropKey = text4;
				return true;
			}
		}
		return false;
	}

	public bool TryNormalizeCropKey(Object? item, out string cropKey)
	{
		cropKey = string.Empty;
		if (item == null)
		{
			return false;
		}
		if (VanillaCropCatalog.TryGetCropKeyForObjectId(((Item)item).ParentSheetIndex, out cropKey))
		{
			return true;
		}
		return TryNormalizeCropKey(((Item)item).Name ?? ((Item)item).DisplayName ?? ((Item)item).ItemId ?? string.Empty, out cropKey);
	}

	private static float ComputeSeasonalDemand(string season, string crop)
	{
		string text = season.ToLowerInvariant();
		string text2 = crop.ToLowerInvariant();
		if (1 == 0)
		{
		}
		float result;
		switch (text)
		{
		case "spring":
			if (!(text2 == "parsnip"))
			{
				if (!(text2 == "cauliflower"))
				{
					goto default;
				}
				result = 1.05f;
				break;
			}
			result = 1.06f;
			break;
		case "summer":
			if (!(text2 == "blueberry"))
			{
				if (!(text2 == "melon"))
				{
					goto default;
				}
				result = 1.06f;
				break;
			}
			result = 1.04f;
			break;
		case "fall":
			if (!(text2 == "pumpkin"))
			{
				if (!(text2 == "cranberry"))
				{
					goto default;
				}
				result = 1.05f;
				break;
			}
			result = 1.08f;
			break;
		default:
			result = 1f;
			break;
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static float Clamp(float value, float min, float max)
	{
		return MathF.Max(min, MathF.Min(max, value));
	}
}
