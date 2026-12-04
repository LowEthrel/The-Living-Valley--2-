using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.CustomNpcFramework.Utilities;
using StardewModdingAPI;

namespace StardewLivingRPG.CustomNpcFramework.Services;

internal sealed class NpcPackLoader
{
	private static readonly Regex[] StyleWarningPatterns = new Regex[5]
	{
		new Regex("as an ai", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("language model", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("out of character", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("game mechanic", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("assistant", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant)
	};

	private static readonly HashSet<string> KnownRomanceAxes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "acts_of_service", "words_of_affirmation", "quality_time", "gift_focus", "touch_affinity" };

	private static readonly HashSet<string> KnownRomanceNextBeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "warmth", "vulnerability", "conflict", "repair", "milestone" };

	private readonly IModHelper _helper;

	private readonly IMonitor _monitor;

	private readonly string _frameworkVersion;

	private readonly CanonBaselineService _canonBaseline;

	private readonly Func<string> _localeResolver;

	private readonly bool _strictCanonValidation;

	public NpcPackLoader(IModHelper helper, IMonitor monitor, string frameworkVersion, CanonBaselineService canonBaseline, Func<string> localeResolver, bool strictCanonValidation)
	{
		_helper = helper;
		_monitor = monitor;
		_frameworkVersion = frameworkVersion;
		_canonBaseline = canonBaseline;
		_localeResolver = localeResolver;
		_strictCanonValidation = strictCanonValidation;
	}

	public IReadOnlyList<LoadedNpcPack> Load(out IReadOnlyList<ValidationIssue> issues)
	{
		List<ValidationIssue> list = new List<ValidationIssue>();
		List<LoadedNpcPack> list2 = new List<LoadedNpcPack>();
		string locale = _localeResolver();
		IContentPack[] array = _helper.ContentPacks.GetOwned().OrderBy((IContentPack p) => p.Manifest.UniqueID, StringComparer.OrdinalIgnoreCase).ToArray();
		IContentPack[] array2 = array;
		foreach (IContentPack val in array2)
		{
			List<ValidationIssue> list3 = new List<ValidationIssue>();
			string packId = val.Manifest.UniqueID ?? string.Empty;
			if (!TryReadManifestExtraField(val.Manifest, "TLVPackVersion", out string value))
			{
				list3.Add(Error(packId, string.Empty, "manifest.json", "E_PACK_VERSION_MISSING", "Missing required manifest field 'TLVPackVersion'."));
			}
			if (!TryReadManifestExtraField(val.Manifest, "TLVFrameworkMinVersion", out string value2))
			{
				list3.Add(Error(packId, string.Empty, "manifest.json", "E_FRAMEWORK_MIN_VERSION_MISSING", "Missing required manifest field 'TLVFrameworkMinVersion'."));
			}
			if (!string.IsNullOrWhiteSpace(value2) && !VersionUtility.IsFrameworkVersionCompatible(_frameworkVersion, value2))
			{
				list3.Add(Error(packId, string.Empty, "manifest.json", "E_FRAMEWORK_VERSION_UNSUPPORTED", $"Pack requires framework version >= {value2}, current is {_frameworkVersion}."));
			}
			NpcListFile npcListFile = val.ReadJsonFile<NpcListFile>("content/npcs.json");
			NpcLoreFile npcLoreFile = val.ReadJsonFile<NpcLoreFile>("content/lore.json");
			PortraitEmotionProfilesFile portraitEmotionProfilesFile = val.ReadJsonFile<PortraitEmotionProfilesFile>("content/portrait-profiles.json");
			bool flag = npcListFile != null && npcListFile.Npcs.Count > 0;
			bool flag2 = npcLoreFile != null && npcLoreFile.Npcs.Count > 0;
			bool flag3 = portraitEmotionProfilesFile != null && portraitEmotionProfilesFile.Npcs.Count > 0 && !flag && !flag2;
			if (!flag3 && !flag)
			{
				list3.Add(Error(packId, string.Empty, "content/npcs.json", "E_NPCS_FILE_MISSING", "Missing or empty required file content/npcs.json."));
			}
			if (!flag3 && !flag2)
			{
				list3.Add(Error(packId, string.Empty, "content/lore.json", "E_LORE_FILE_MISSING", "Missing or empty required file content/lore.json."));
			}
			NpcModulesFile modulesFile = val.ReadJsonFile<NpcModulesFile>("content/modules.json") ?? new NpcModulesFile();
			CanonDeltaFile deltaFile = val.ReadJsonFile<CanonDeltaFile>("content/canon-delta.json") ?? new CanonDeltaFile();
			NpcLoreFile loreFile = MergeLocaleOverlay(val, npcLoreFile ?? new NpcLoreFile(), locale);
			Dictionary<string, LoveLanguageNpcConfig> romanceByToken = LoadRomanceLlmConfigs(val, packId, list3);
			Dictionary<string, NpcActivityContextConfig> activityContextByToken = LoadActivityContextConfigs(val, packId, list3);
			if (list3.Any((ValidationIssue i) => i.Severity == ValidationSeverity.Error))
			{
				list.AddRange(list3);
				continue;
			}
			if (flag3)
			{
				list.AddRange(list3);
				continue;
			}
			LoadedNpcPack loadedNpcPack = BuildValidatedPack(val, value, value2, npcListFile, loreFile, modulesFile, deltaFile, romanceByToken, activityContextByToken, list3);
			list.AddRange(list3);
			if (loadedNpcPack != null)
			{
				list2.Add(loadedNpcPack);
			}
		}
		issues = list;
		_monitor.Log($"Discovered content packs: {array.Length}; loaded valid packs: {list2.Count}.", (LogLevel)2);
		return list2;
	}

	private LoadedNpcPack? BuildValidatedPack(IContentPack pack, string packFormatVersion, string frameworkMinVersion, NpcListFile npcFile, NpcLoreFile loreFile, NpcModulesFile modulesFile, CanonDeltaFile deltaFile, IReadOnlyDictionary<string, LoveLanguageNpcConfig> romanceByToken, IReadOnlyDictionary<string, NpcActivityContextConfig> activityContextByToken, List<ValidationIssue> issues)
	{
		string packId = pack.Manifest.UniqueID ?? string.Empty;
		Dictionary<string, FrameworkNpcRecord> dictionary = new Dictionary<string, FrameworkNpcRecord>(StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, NpcLoreEntry> dictionary2 = loreFile.Npcs.ToDictionary((KeyValuePair<string, NpcLoreEntry> kv) => TextTokenUtility.NormalizeToken(kv.Key), (KeyValuePair<string, NpcLoreEntry> kv) => kv.Value, StringComparer.OrdinalIgnoreCase);
		Dictionary<string, NpcModuleConfig> dictionary3 = modulesFile.Npcs.ToDictionary((KeyValuePair<string, NpcModuleConfig> kv) => TextTokenUtility.NormalizeToken(kv.Key), (KeyValuePair<string, NpcModuleConfig> kv) => kv.Value ?? new NpcModuleConfig(), StringComparer.OrdinalIgnoreCase);
		HashSet<string> hashSet2 = new HashSet<string>(_canonBaseline.CanonLocationTokens, StringComparer.OrdinalIgnoreCase);
		foreach (string additionalLocationToken in deltaFile.AdditionalLocationTokens)
		{
			string text = TextTokenUtility.NormalizeToken(additionalLocationToken);
			if (!string.IsNullOrWhiteSpace(text))
			{
				hashSet2.Add(text);
			}
		}
		HashSet<string> hashSet3 = new HashSet<string>(_canonBaseline.TimelineAnchors, StringComparer.OrdinalIgnoreCase);
		foreach (string additionalTimelineAnchor in deltaFile.AdditionalTimelineAnchors)
		{
			string text2 = TextTokenUtility.NormalizeToken(additionalTimelineAnchor);
			if (!string.IsNullOrWhiteSpace(text2))
			{
				hashSet3.Add(text2);
			}
		}
		foreach (NpcIdentityEntry npc in npcFile.Npcs)
		{
			string text3 = TextTokenUtility.NormalizeToken(npc.Id);
			if (string.IsNullOrWhiteSpace(text3))
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_NPC_ID_INVALID", "Npc id is missing or invalid."));
				continue;
			}
			if (!hashSet.Add(text3))
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_NPC_ID_DUPLICATE", "Duplicate npc id '" + npc.Id + "'."));
				continue;
			}
			if (_canonBaseline.CanonNpcTokens.Contains(text3) && _strictCanonValidation)
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_CANON_NPC_COLLISION", $"Npc id '{npc.Id}' collides with TLV baseline canon npc token '{text3}'."));
				continue;
			}
			if (string.IsNullOrWhiteSpace(npc.DisplayName))
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_NPC_DISPLAY_NAME_MISSING", "DisplayName is required."));
				continue;
			}
			string text4 = TextTokenUtility.NormalizeToken(npc.HomeRegion);
			if (_strictCanonValidation && string.IsNullOrWhiteSpace(text4))
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_HOME_REGION_REQUIRED", "HomeRegion is required in strict canon mode."));
				continue;
			}
			if (_strictCanonValidation && !string.IsNullOrWhiteSpace(text4) && !hashSet2.Contains(text4))
			{
				issues.Add(Error(packId, npc.Id, "content/npcs.json", "E_HOME_REGION_UNKNOWN", "HomeRegion '" + npc.HomeRegion + "' is not in TLV canon baseline or this pack's canon-delta."));
				continue;
			}
			if (!dictionary2.TryGetValue(text3, out var value))
			{
				issues.Add(Error(packId, npc.Id, "content/lore.json", "E_NPC_LORE_MISSING", "No lore entry was found for npc id '" + npc.Id + "'."));
				continue;
			}
			ValidateLoreEntry(packId, npc, value, hashSet2, hashSet3, issues);
			if (!issues.Any((ValidationIssue i) => i.Severity == ValidationSeverity.Error && i.PackId.Equals(packId, StringComparison.OrdinalIgnoreCase) && i.NpcId.Equals(npc.Id, StringComparison.OrdinalIgnoreCase)))
			{
				if (!dictionary3.TryGetValue(text3, out var value2))
				{
					value2 = new NpcModuleConfig();
				}
				string[] aliases = (from a in npc.Aliases
					where !string.IsNullOrWhiteSpace(a)
					select a.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
				string[] tags = (from t in npc.Tags
					where !string.IsNullOrWhiteSpace(t)
					select TextTokenUtility.NormalizeToken(t) into t
					where !string.IsNullOrWhiteSpace(t)
					select t).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
				dictionary[text3] = new FrameworkNpcRecord
				{
					PackId = packId,
					PackName = (pack.Manifest.Name ?? packId),
					NpcToken = text3,
					NpcId = npc.Id.Trim(),
					DisplayName = npc.DisplayName.Trim(),
					HomeRegionToken = text4,
					Aliases = aliases,
					Tags = tags,
					Lore = value,
					Modules = value2
				};
			}
		}
		if (issues.Any((ValidationIssue i) => i.Severity == ValidationSeverity.Error && i.PackId.Equals(packId, StringComparison.OrdinalIgnoreCase)))
		{
			return null;
		}
		Dictionary<string, string> dictionary4 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var (text7, text8) in loreFile.Locations)
		{
			string text9 = TextTokenUtility.NormalizeToken(text7);
			if (!string.IsNullOrWhiteSpace(text9) && !string.IsNullOrWhiteSpace(text8))
			{
				if (_strictCanonValidation && !hashSet2.Contains(text9))
				{
					issues.Add(Error(packId, string.Empty, "content/lore.json", "E_LOCATION_LORE_UNKNOWN", "Location lore token '" + text7 + "' is not in TLV baseline or pack canon-delta."));
				}
				else
				{
					dictionary4[text9] = TextTokenUtility.CompactWhitespace(text8);
				}
			}
		}
		if (issues.Any((ValidationIssue i) => i.Severity == ValidationSeverity.Error && i.PackId.Equals(packId, StringComparison.OrdinalIgnoreCase)))
		{
			return null;
		}
		return new LoadedNpcPack
		{
			PackId = packId,
			PackName = (pack.Manifest.Name ?? packId),
			PackVersion = packFormatVersion,
			FrameworkMinVersion = frameworkMinVersion,
			NpcsByToken = dictionary,
			LocationLoreByToken = dictionary4,
			RomanceLlmByNpcToken = romanceByToken,
			ActivityContextByNpcToken = activityContextByToken
		};
	}

	private Dictionary<string, LoveLanguageNpcConfig> LoadRomanceLlmConfigs(IContentPack pack, string packId, List<ValidationIssue> issues)
	{
		Dictionary<string, LoveLanguageNpcConfig> merged = new Dictionary<string, LoveLanguageNpcConfig>(StringComparer.OrdinalIgnoreCase);
		MergeFromPath("content/romance-llm.json");
		string path = Path.Combine(pack.DirectoryPath, "content");
		if (Directory.Exists(path))
		{
			foreach (string item in Directory.GetFiles(path, "romance-llm-*.json", SearchOption.TopDirectoryOnly).OrderBy((string result) => result, StringComparer.OrdinalIgnoreCase))
			{
				string fileName = Path.GetFileName(item);
				if (!string.Equals(fileName, "romance-llm.json", StringComparison.OrdinalIgnoreCase))
				{
					MergeFromPath("content/" + fileName);
				}
			}
		}
		return merged;
		void MergeFromPath(string relativePath)
		{
			NpcRomanceLlmFile npcRomanceLlmFile = pack.ReadJsonFile<NpcRomanceLlmFile>(relativePath);
			if (npcRomanceLlmFile == null || npcRomanceLlmFile.Npcs.Count == 0)
			{
				return;
			}
			foreach (var (raw, loveLanguageNpcConfig2) in npcRomanceLlmFile.Npcs)
			{
				string text2 = TextTokenUtility.NormalizeToken(raw);
				if (string.IsNullOrWhiteSpace(text2))
				{
					issues.Add(Warning(packId, string.Empty, relativePath, "W_ROMANCE_NPC_KEY_INVALID", "Skipped romance entry with an empty NPC key."));
				}
				else
				{
					LoveLanguageNpcConfig loveLanguageNpcConfig3 = loveLanguageNpcConfig2 ?? new LoveLanguageNpcConfig();
					if (ValidateAndNormalizeRomanceConfig(packId, text2, relativePath, loveLanguageNpcConfig3, issues))
					{
						merged[text2] = loveLanguageNpcConfig3;
					}
				}
			}
		}
	}

	private Dictionary<string, NpcActivityContextConfig> LoadActivityContextConfigs(IContentPack pack, string packId, List<ValidationIssue> issues)
	{
		Dictionary<string, NpcActivityContextConfig> merged = new Dictionary<string, NpcActivityContextConfig>(StringComparer.OrdinalIgnoreCase);
		MergeFromPath("content/activity-context.json");
		string path = Path.Combine(pack.DirectoryPath, "content");
		if (Directory.Exists(path))
		{
			foreach (string item in Directory.GetFiles(path, "activity-context-*.json", SearchOption.TopDirectoryOnly).OrderBy((string result) => result, StringComparer.OrdinalIgnoreCase))
			{
				string fileName = Path.GetFileName(item);
				if (!string.Equals(fileName, "activity-context.json", StringComparison.OrdinalIgnoreCase))
				{
					MergeFromPath("content/" + fileName);
				}
			}
		}
		return merged;
		void MergeFromPath(string relativePath)
		{
			NpcActivityContextFile npcActivityContextFile = pack.ReadJsonFile<NpcActivityContextFile>(relativePath);
			if (npcActivityContextFile == null || npcActivityContextFile.Npcs.Count == 0)
			{
				return;
			}
			foreach (var (raw, npcActivityContextConfig2) in npcActivityContextFile.Npcs)
			{
				string text2 = TextTokenUtility.NormalizeToken(raw);
				if (string.IsNullOrWhiteSpace(text2))
				{
					issues.Add(Warning(packId, string.Empty, relativePath, "W_ACTIVITY_NPC_KEY_INVALID", "Skipped activity context entry with an empty NPC key."));
				}
				else
				{
					NpcActivityContextConfig npcActivityContextConfig3 = npcActivityContextConfig2 ?? new NpcActivityContextConfig();
					if (ValidateAndNormalizeActivityContextConfig(packId, text2, relativePath, npcActivityContextConfig3, issues))
					{
						merged[text2] = npcActivityContextConfig3;
					}
				}
			}
		}
	}

	private static bool ValidateAndNormalizeActivityContextConfig(string packId, string npcToken, string sourcePath, NpcActivityContextConfig config, List<ValidationIssue> issues)
	{
		config.FallbackActivity = TextTokenUtility.CompactWhitespace(config.FallbackActivity);
		if (config.Hotspots == null)
		{
			List<NpcActivityHotspotConfig> list = (config.Hotspots = new List<NpcActivityHotspotConfig>());
		}
		List<NpcActivityHotspotConfig> list3 = new List<NpcActivityHotspotConfig>(config.Hotspots.Count);
		foreach (NpcActivityHotspotConfig hotspot in config.Hotspots)
		{
			if (hotspot != null)
			{
				string text = TextTokenUtility.CompactWhitespace(hotspot.Location);
				string text2 = TextTokenUtility.CompactWhitespace(hotspot.Activity);
				if (string.IsNullOrWhiteSpace(text))
				{
					issues.Add(Warning(packId, npcToken, sourcePath, "W_ACTIVITY_LOCATION_MISSING", "Skipped activity hotspot with empty location."));
					continue;
				}
				if (string.IsNullOrWhiteSpace(text2))
				{
					issues.Add(Warning(packId, npcToken, sourcePath, "W_ACTIVITY_TEXT_MISSING", "Skipped activity hotspot at '" + text + "' with empty activity text."));
					continue;
				}
				list3.Add(new NpcActivityHotspotConfig
				{
					Location = text,
					TileX = Math.Max(0, hotspot.TileX),
					TileY = Math.Max(0, hotspot.TileY),
					Radius = Math.Clamp(hotspot.Radius, 1, 8),
					Activity = text2
				});
			}
		}
		if (list3.Count == 0 && string.IsNullOrWhiteSpace(config.FallbackActivity))
		{
			issues.Add(Warning(packId, npcToken, sourcePath, "W_ACTIVITY_EMPTY", "Activity context config has no usable hotspots and no fallback activity."));
		}
		config.Hotspots = list3;
		return true;
	}

	private static bool ValidateAndNormalizeRomanceConfig(string packId, string npcToken, string sourcePath, LoveLanguageNpcConfig config, List<ValidationIssue> issues)
	{
		config.Mechanic = (string.IsNullOrWhiteSpace(config.Mechanic) ? "LoveLanguageEngine" : config.Mechanic.Trim());
		if (!string.Equals(config.Mechanic, "LoveLanguageEngine", StringComparison.OrdinalIgnoreCase))
		{
			issues.Add(Error(packId, npcToken, sourcePath, "E_ROMANCE_MECHANIC_UNSUPPORTED", "Romance mechanic '" + config.Mechanic + "' is unsupported. Expected 'LoveLanguageEngine'."));
			return false;
		}
		config.ProfileAxes = NormalizeTokenList(config.ProfileAxes);
		if (config.ProfileAxes.Count == 0)
		{
			issues.Add(Error(packId, npcToken, sourcePath, "E_ROMANCE_AXES_MISSING", "LoveLanguageEngine ProfileAxes must contain at least one axis."));
			return false;
		}
		foreach (string profileAxis in config.ProfileAxes)
		{
			if (!KnownRomanceAxes.Contains(profileAxis))
			{
				issues.Add(Warning(packId, npcToken, sourcePath, "W_ROMANCE_AXIS_UNKNOWN", "ProfileAxes contains uncommon axis '" + profileAxis + "'."));
			}
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = config;
		if (loveLanguageNpcConfig.LLMOutputContract == null)
		{
			LoveLanguageOutputContract loveLanguageOutputContract = (loveLanguageNpcConfig.LLMOutputContract = new LoveLanguageOutputContract());
		}
		config.LLMOutputContract.RequiredFields = NormalizeTokenList(config.LLMOutputContract.RequiredFields);
		config.LLMOutputContract.NextBeatAllowed = NormalizeTokenList(config.LLMOutputContract.NextBeatAllowed);
		if (config.LLMOutputContract.RequiredFields.Count == 0)
		{
			issues.Add(Error(packId, npcToken, sourcePath, "E_ROMANCE_REQUIRED_FIELDS_MISSING", "LLMOutputContract.RequiredFields must include at least one field."));
			return false;
		}
		foreach (string item in config.LLMOutputContract.NextBeatAllowed)
		{
			if (!KnownRomanceNextBeats.Contains(item))
			{
				issues.Add(Error(packId, npcToken, sourcePath, "E_ROMANCE_NEXT_BEAT_INVALID", "NextBeatAllowed contains invalid value '" + item + "'."));
				return false;
			}
		}
		loveLanguageNpcConfig = config;
		if (loveLanguageNpcConfig.MicroDateWhitelist == null)
		{
			LoveLanguageMicroDateWhitelist loveLanguageMicroDateWhitelist = (loveLanguageNpcConfig.MicroDateWhitelist = new LoveLanguageMicroDateWhitelist());
		}
		config.MicroDateWhitelist.ObjectiveTypes = NormalizeTokenList(config.MicroDateWhitelist.ObjectiveTypes);
		config.MicroDateWhitelist.RewardBundles = NormalizeTrimmedList(config.MicroDateWhitelist.RewardBundles);
		if (config.MicroDateWhitelist.ObjectiveTypes.Count == 0)
		{
			issues.Add(Warning(packId, npcToken, sourcePath, "W_ROMANCE_OBJECTIVES_EMPTY", "MicroDateWhitelist.ObjectiveTypes is empty; objective whitelist checks will be skipped for this NPC."));
		}
		if (config.MicroDateWhitelist.RewardBundles.Count == 0)
		{
			issues.Add(Warning(packId, npcToken, sourcePath, "W_ROMANCE_REWARDS_EMPTY", "MicroDateWhitelist.RewardBundles is empty; reward whitelist checks will be skipped for this NPC."));
		}
		config.FallbackTopics = NormalizeTrimmedList(config.FallbackTopics);
		config.StateKey = (config.StateKey ?? string.Empty).Trim();
		config.Version = (string.IsNullOrWhiteSpace(config.Version) ? "1.0.0" : config.Version.Trim());
		return true;
	}

	private static List<string> NormalizeTokenList(IEnumerable<string>? values)
	{
		List<string> list = new List<string>();
		if (values == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string value in values)
		{
			string text = NormalizeStrictToken(value);
			if (!string.IsNullOrWhiteSpace(text) && hashSet.Add(text))
			{
				list.Add(text);
			}
		}
		return list;
	}

	private static string NormalizeStrictToken(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		string text = value.Trim().ToLowerInvariant();
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		bool flag = false;
		string text2 = text;
		foreach (char c in text2)
		{
			if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
			{
				stringBuilder.Append(c);
				flag = false;
				continue;
			}
			bool flag2;
			switch (c)
			{
			case ' ':
			case '-':
			case '.':
			case '_':
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			if (flag2 && stringBuilder.Length > 0 && !flag)
			{
				stringBuilder.Append('_');
				flag = true;
			}
		}
		return stringBuilder.ToString().Trim('_');
	}

	private static List<string> NormalizeTrimmedList(IEnumerable<string>? values)
	{
		List<string> list = new List<string>();
		if (values == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string value in values)
		{
			string text = (value ?? string.Empty).Trim();
			if (!string.IsNullOrWhiteSpace(text) && hashSet.Add(text))
			{
				list.Add(text);
			}
		}
		return list;
	}

	private NpcLoreFile MergeLocaleOverlay(IContentPack pack, NpcLoreFile baseLore, string locale)
	{
		NpcLoreFile npcLoreFile = new NpcLoreFile();
		string key;
		NpcLoreEntry value;
		foreach (KeyValuePair<string, NpcLoreEntry> npc in baseLore.Npcs)
		{
			npc.Deconstruct(out key, out value);
			string key2 = key;
			NpcLoreEntry value2 = value;
			npcLoreFile.Npcs[key2] = value2;
		}
		string key3;
		foreach (KeyValuePair<string, string> location in baseLore.Locations)
		{
			location.Deconstruct(out key, out key3);
			string key4 = key;
			string value3 = key3;
			npcLoreFile.Locations[key4] = value3;
		}
		foreach (string item in BuildLocaleFallback(locale))
		{
			string text = "i18n/lore." + item + ".json";
			NpcLoreFile npcLoreFile2 = pack.ReadJsonFile<NpcLoreFile>(text);
			if (npcLoreFile2 == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, NpcLoreEntry> npc2 in npcLoreFile2.Npcs)
			{
				npc2.Deconstruct(out key3, out value);
				string key5 = key3;
				NpcLoreEntry overlay = value;
				npcLoreFile.Npcs[key5] = MergeLoreEntry(npcLoreFile.Npcs.TryGetValue(key5, out NpcLoreEntry value4) ? value4 : new NpcLoreEntry(), overlay);
			}
			foreach (KeyValuePair<string, string> location2 in npcLoreFile2.Locations)
			{
				location2.Deconstruct(out key3, out key);
				string key6 = key3;
				string value5 = key;
				npcLoreFile.Locations[key6] = value5;
			}
		}
		return npcLoreFile;
	}

	private static NpcLoreEntry MergeLoreEntry(NpcLoreEntry original, NpcLoreEntry overlay)
	{
		if (!string.IsNullOrWhiteSpace(overlay.Role))
		{
			original.Role = overlay.Role.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.Persona))
		{
			original.Persona = overlay.Persona.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.Speech))
		{
			original.Speech = overlay.Speech.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.Ties))
		{
			original.Ties = overlay.Ties.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.Boundaries))
		{
			original.Boundaries = overlay.Boundaries.Trim();
		}
		if (overlay.TimelineAnchors.Count > 0)
		{
			original.TimelineAnchors = overlay.TimelineAnchors;
		}
		if (overlay.KnownLocations.Count > 0)
		{
			original.KnownLocations = overlay.KnownLocations;
		}
		if (overlay.TiesToNpcs.Count > 0)
		{
			original.TiesToNpcs = overlay.TiesToNpcs;
		}
		if (overlay.ForbiddenClaims.Count > 0)
		{
			original.ForbiddenClaims = overlay.ForbiddenClaims;
		}
		return original;
	}

	private static IEnumerable<string> BuildLocaleFallback(string locale)
	{
		if (!string.IsNullOrWhiteSpace(locale))
		{
			string normalized = locale.Trim().Replace('_', '-').ToLowerInvariant();
			yield return normalized;
			int dash = normalized.IndexOf('-', StringComparison.Ordinal);
			if (dash > 0)
			{
				yield return normalized.Substring(0, dash);
			}
		}
	}

	private void ValidateLoreEntry(string packId, NpcIdentityEntry npc, NpcLoreEntry lore, HashSet<string> allowedLocationTokens, HashSet<string> allowedTimelineAnchors, List<ValidationIssue> issues)
	{
		ValidateRequiredLoreText(packId, npc.Id, "Role", lore.Role, issues);
		ValidateRequiredLoreText(packId, npc.Id, "Persona", lore.Persona, issues);
		ValidateRequiredLoreText(packId, npc.Id, "Speech", lore.Speech, issues);
		ValidateRequiredLoreText(packId, npc.Id, "Ties", lore.Ties, issues);
		ValidateRequiredLoreText(packId, npc.Id, "Boundaries", lore.Boundaries, issues);
		ValidateStyleWarnings(packId, npc.Id, "Role", lore.Role, issues);
		ValidateStyleWarnings(packId, npc.Id, "Persona", lore.Persona, issues);
		ValidateStyleWarnings(packId, npc.Id, "Speech", lore.Speech, issues);
		ValidateStyleWarnings(packId, npc.Id, "Ties", lore.Ties, issues);
		ValidateStyleWarnings(packId, npc.Id, "Boundaries", lore.Boundaries, issues);
		if (!_strictCanonValidation)
		{
			return;
		}
		foreach (string knownLocation in lore.KnownLocations)
		{
			string text = TextTokenUtility.NormalizeToken(knownLocation);
			if (!string.IsNullOrWhiteSpace(text) && !allowedLocationTokens.Contains(text))
			{
				issues.Add(Error(packId, npc.Id, "content/lore.json", "E_NPC_LOCATION_UNKNOWN", "KnownLocations entry '" + knownLocation + "' is not in TLV baseline or this pack's canon-delta."));
			}
		}
		foreach (string timelineAnchor in lore.TimelineAnchors)
		{
			string text2 = TextTokenUtility.NormalizeToken(timelineAnchor);
			if (!string.IsNullOrWhiteSpace(text2) && !allowedTimelineAnchors.Contains(text2))
			{
				issues.Add(Error(packId, npc.Id, "content/lore.json", "E_TIMELINE_ANCHOR_UNKNOWN", "TimelineAnchors entry '" + timelineAnchor + "' is not in TLV baseline or this pack's canon-delta."));
			}
		}
		foreach (string forbiddenClaimPattern in _canonBaseline.ForbiddenClaimPatterns)
		{
			if (!string.IsNullOrWhiteSpace(forbiddenClaimPattern) && (ContainsPattern(lore.Role, forbiddenClaimPattern) || ContainsPattern(lore.Persona, forbiddenClaimPattern) || ContainsPattern(lore.Speech, forbiddenClaimPattern) || ContainsPattern(lore.Ties, forbiddenClaimPattern) || ContainsPattern(lore.Boundaries, forbiddenClaimPattern)))
			{
				issues.Add(Error(packId, npc.Id, "content/lore.json", "E_CANON_PATTERN_MATCH", "Lore text matched forbidden canon pattern '" + forbiddenClaimPattern + "'."));
			}
		}
	}

	private static void ValidateRequiredLoreText(string packId, string npcId, string field, string value, List<ValidationIssue> issues)
	{
		string text = TextTokenUtility.CompactWhitespace(value);
		if (text.Length < 12)
		{
			issues.Add(new ValidationIssue
			{
				Severity = ValidationSeverity.Error,
				Code = "E_LORE_FIELD_TOO_SHORT",
				Message = field + " must be at least 12 characters to support roleplay immersion.",
				PackId = packId,
				NpcId = npcId,
				SourcePath = "content/lore.json"
			});
		}
	}

	private static void ValidateStyleWarnings(string packId, string npcId, string field, string value, List<ValidationIssue> issues)
	{
		string text = TextTokenUtility.CompactWhitespace(value);
		if (text.Length < 32)
		{
			issues.Add(new ValidationIssue
			{
				Severity = ValidationSeverity.Warning,
				Code = "W_STYLE_DETAIL_THIN",
				Message = field + " is very short and may reduce immersion depth.",
				PackId = packId,
				NpcId = npcId,
				SourcePath = "content/lore.json"
			});
		}
		Regex[] styleWarningPatterns = StyleWarningPatterns;
		foreach (Regex regex in styleWarningPatterns)
		{
			if (regex.IsMatch(text))
			{
				issues.Add(new ValidationIssue
				{
					Severity = ValidationSeverity.Warning,
					Code = "W_STYLE_META_LANGUAGE",
					Message = $"{field} contains meta language ('{regex}'), which can break immersion.",
					PackId = packId,
					NpcId = npcId,
					SourcePath = "content/lore.json"
				});
			}
		}
	}

	private static bool ContainsPattern(string text, string pattern)
	{
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(pattern))
		{
			return false;
		}
		return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private static ValidationIssue Warning(string packId, string npcId, string sourcePath, string code, string message)
	{
		return new ValidationIssue
		{
			Severity = ValidationSeverity.Warning,
			Code = code,
			Message = message,
			PackId = packId,
			NpcId = npcId,
			SourcePath = sourcePath
		};
	}

	private static ValidationIssue Error(string packId, string npcId, string sourcePath, string code, string message)
	{
		return new ValidationIssue
		{
			Severity = ValidationSeverity.Error,
			Code = code,
			Message = message,
			PackId = packId,
			NpcId = npcId,
			SourcePath = sourcePath
		};
	}

	private static bool TryReadManifestExtraField(object manifest, string key, out string value)
	{
		value = string.Empty;
		object obj = manifest.GetType().GetProperty("ExtraFields")?.GetValue(manifest);
		if (obj == null)
		{
			return false;
		}
		if (obj is IDictionary dictionary)
		{
			foreach (DictionaryEntry item in dictionary)
			{
				if (!(item.Key is string text) || !text.Equals(key, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (item.Value == null)
				{
					return false;
				}
				value = item.Value.ToString() ?? string.Empty;
				return !string.IsNullOrWhiteSpace(value);
			}
			return false;
		}
		if (obj is IEnumerable enumerable)
		{
			foreach (object item2 in enumerable)
			{
				if (item2 == null)
				{
					continue;
				}
				Type type = item2.GetType();
				PropertyInfo property = type.GetProperty("Key");
				PropertyInfo property2 = type.GetProperty("Value");
				if ((object)property != null && (object)property2 != null)
				{
					string text2 = property.GetValue(item2)?.ToString() ?? string.Empty;
					if (text2.Equals(key, StringComparison.OrdinalIgnoreCase))
					{
						value = property2.GetValue(item2)?.ToString() ?? string.Empty;
						return !string.IsNullOrWhiteSpace(value);
					}
				}
			}
		}
		MethodInfo method = obj.GetType().GetMethod("ContainsKey", new Type[1] { typeof(string) });
		PropertyInfo property3 = obj.GetType().GetProperty("Item", new Type[1] { typeof(string) });
		if ((object)method != null && (object)property3 != null && method.Invoke(obj, new object[1] { key }) as bool? == true)
		{
			value = property3.GetValue(obj, new object[1] { key })?.ToString() ?? string.Empty;
			return !string.IsNullOrWhiteSpace(value);
		}
		return false;
	}

	private static bool? AsNullableBool(object? value)
	{
		if (value is bool value2)
		{
			return value2;
		}
		if (value == null)
		{
			return null;
		}
		if (bool.TryParse(value.ToString(), out var result))
		{
			return result;
		}
		return null;
	}
}
