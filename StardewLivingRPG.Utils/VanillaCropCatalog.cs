using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using StardewValley;

namespace StardewLivingRPG.Utils;

public static class VanillaCropCatalog
{
	private const int VegetableCategory = -75;

	private const int FruitCategory = -79;

	private const int EggCategory = -5;

	private const int MilkCategory = -6;

	private static readonly object Sync = new object();

	private static Dictionary<string, VanillaCropEntry>? _cachedEntries;

	private static readonly Dictionary<string, VanillaCropEntry> FallbackEntries = new Dictionary<string, VanillaCropEntry>(StringComparer.OrdinalIgnoreCase)
	{
		["parsnip"] = new VanillaCropEntry
		{
			ObjectId = 24,
			BasePrice = 35
		},
		["potato"] = new VanillaCropEntry
		{
			ObjectId = 192,
			BasePrice = 80
		},
		["cauliflower"] = new VanillaCropEntry
		{
			ObjectId = 190,
			BasePrice = 175
		},
		["blueberry"] = new VanillaCropEntry
		{
			ObjectId = 258,
			BasePrice = 50
		},
		["melon"] = new VanillaCropEntry
		{
			ObjectId = 254,
			BasePrice = 250
		},
		["pumpkin"] = new VanillaCropEntry
		{
			ObjectId = 276,
			BasePrice = 320
		},
		["cranberry"] = new VanillaCropEntry
		{
			ObjectId = 282,
			BasePrice = 75
		},
		["corn"] = new VanillaCropEntry
		{
			ObjectId = 270,
			BasePrice = 50
		},
		["wheat"] = new VanillaCropEntry
		{
			ObjectId = 262,
			BasePrice = 25
		},
		["tomato"] = new VanillaCropEntry
		{
			ObjectId = 256,
			BasePrice = 60
		},
		["egg"] = new VanillaCropEntry
		{
			ObjectId = 176,
			BasePrice = 50
		},
		["large_egg"] = new VanillaCropEntry
		{
			ObjectId = 174,
			BasePrice = 95
		},
		["brown_egg"] = new VanillaCropEntry
		{
			ObjectId = 180,
			BasePrice = 50
		},
		["large_brown_egg"] = new VanillaCropEntry
		{
			ObjectId = 182,
			BasePrice = 95
		},
		["duck_egg"] = new VanillaCropEntry
		{
			ObjectId = 442,
			BasePrice = 95
		},
		["void_egg"] = new VanillaCropEntry
		{
			ObjectId = 305,
			BasePrice = 65
		},
		["milk"] = new VanillaCropEntry
		{
			ObjectId = 184,
			BasePrice = 125
		},
		["large_milk"] = new VanillaCropEntry
		{
			ObjectId = 186,
			BasePrice = 190
		},
		["goat_milk"] = new VanillaCropEntry
		{
			ObjectId = 436,
			BasePrice = 225
		},
		["large_goat_milk"] = new VanillaCropEntry
		{
			ObjectId = 438,
			BasePrice = 345
		}
	};

	public static IReadOnlyDictionary<string, VanillaCropEntry> GetEntries()
	{
		if (_cachedEntries != null)
		{
			return _cachedEntries;
		}
		lock (Sync)
		{
			if (_cachedEntries != null)
			{
				return _cachedEntries;
			}
			Dictionary<string, VanillaCropEntry> dictionary = BuildFromRuntimeObjectData();
			if (dictionary.Count == 0)
			{
				_cachedEntries = new Dictionary<string, VanillaCropEntry>(FallbackEntries, StringComparer.OrdinalIgnoreCase);
				return _cachedEntries;
			}
			foreach (var (key, value) in FallbackEntries)
			{
				if (!dictionary.ContainsKey(key))
				{
					dictionary[key] = value;
				}
			}
			_cachedEntries = dictionary;
			return _cachedEntries;
		}
	}

	public static string NormalizeCropKey(string? rawName)
	{
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return string.Empty;
		}
		string input = rawName.Trim().ToLowerInvariant();
		input = Regex.Replace(input, "[^a-z0-9]+", "_", RegexOptions.CultureInvariant);
		return input.Trim('_');
	}

	public static bool TryGetCropKeyForObjectId(int objectId, out string cropKey)
	{
		cropKey = string.Empty;
		if (objectId <= 0)
		{
			return false;
		}
		foreach (var (text2, vanillaCropEntry2) in GetEntries())
		{
			if (vanillaCropEntry2.ObjectId != objectId)
			{
				continue;
			}
			cropKey = text2;
			return true;
		}
		return false;
	}

	private static Dictionary<string, VanillaCropEntry> BuildFromRuntimeObjectData()
	{
		Dictionary<string, VanillaCropEntry> dictionary = new Dictionary<string, VanillaCropEntry>(StringComparer.OrdinalIgnoreCase);
		object obj = TryGetGame1ObjectData();
		if (!(obj is IDictionary dictionary2))
		{
			return dictionary;
		}
		foreach (DictionaryEntry item in dictionary2)
		{
			if (item.Value == null || !TryReadIntMember(item.Value, "Category", out var value) || (value != -75 && value != -79 && value != -5 && value != -6) || !TryReadIntMember(item.Value, "Price", out var value2) || value2 <= 0)
			{
				continue;
			}
			string text = TryReadStringMember(item.Value, "Name", "DisplayName");
			if (string.IsNullOrWhiteSpace(text))
			{
				continue;
			}
			string s = Convert.ToString(item.Key, CultureInfo.InvariantCulture);
			if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				string text2 = NormalizeCropKey(text);
				if (!string.IsNullOrWhiteSpace(text2) && !dictionary.ContainsKey(text2))
				{
					dictionary[text2] = new VanillaCropEntry
					{
						ObjectId = result,
						BasePrice = value2
					};
				}
			}
		}
		return dictionary;
	}

	private static object? TryGetGame1ObjectData()
	{
		BindingFlags bindingAttr = BindingFlags.IgnoreCase | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		PropertyInfo property = typeof(Game1).GetProperty("objectData", bindingAttr);
		if ((object)property != null)
		{
			return property.GetValue(null);
		}
		return typeof(Game1).GetField("objectData", bindingAttr)?.GetValue(null);
	}

	private static bool TryReadIntMember(object source, string memberName, out int value)
	{
		value = 0;
		BindingFlags bindingAttr = BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		PropertyInfo property = source.GetType().GetProperty(memberName, bindingAttr);
		if ((object)property != null)
		{
			object value2 = property.GetValue(source);
			if (value2 != null && int.TryParse(Convert.ToString(value2, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
			{
				return true;
			}
		}
		FieldInfo field = source.GetType().GetField(memberName, bindingAttr);
		if ((object)field != null)
		{
			object value3 = field.GetValue(source);
			if (value3 != null && int.TryParse(Convert.ToString(value3, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
			{
				return true;
			}
		}
		return false;
	}

	private static string? TryReadStringMember(object source, params string[] memberNames)
	{
		BindingFlags bindingAttr = BindingFlags.IgnoreCase | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
		foreach (string name in memberNames)
		{
			PropertyInfo property = source.GetType().GetProperty(name, bindingAttr);
			if ((object)property != null)
			{
				string text = Convert.ToString(property.GetValue(source), CultureInfo.InvariantCulture);
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
			FieldInfo field = source.GetType().GetField(name, bindingAttr);
			if ((object)field != null)
			{
				string text2 = Convert.ToString(field.GetValue(source), CultureInfo.InvariantCulture);
				if (!string.IsNullOrWhiteSpace(text2))
				{
					return text2;
				}
			}
		}
		return null;
	}
}
