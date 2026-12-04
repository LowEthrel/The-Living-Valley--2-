using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.CustomNpcFramework.Utilities;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.CustomNpcFramework.Services;

internal sealed class PortraitEmotionProfileService
{
	private sealed class RuntimePortraitProfile
	{
		public string Token { get; }

		public string SourceId { get; }

		public string SourcePath { get; }

		public IReadOnlyList<string> Aliases { get; }

		public RuntimeFrameMap DefaultFrames { get; }

		public IReadOnlyList<RuntimePortraitVariant> Variants { get; }

		public RuntimePortraitProfile(string token, string sourceId, string sourcePath, IReadOnlyList<string> aliases, RuntimeFrameMap defaultFrames, IReadOnlyList<RuntimePortraitVariant> variants)
		{
			Token = token;
			SourceId = sourceId;
			SourcePath = sourcePath;
			Aliases = aliases;
			DefaultFrames = defaultFrames;
			Variants = variants;
		}
	}

	private sealed class RuntimePortraitVariant
	{
		public string Id { get; }

		public int Priority { get; }

		public int FrameOffset { get; }

		public IReadOnlyList<string> AppearanceIdContains { get; }

		public IReadOnlyList<string> Seasons { get; }

		public IReadOnlyList<string> Locations { get; }

		public IReadOnlyList<string> NpcNames { get; }

		public RuntimeFrameMap Frames { get; }

		public RuntimePortraitVariant(string id, int priority, int frameOffset, IReadOnlyList<string> appearanceIdContains, IReadOnlyList<string> seasons, IReadOnlyList<string> locations, IReadOnlyList<string> npcNames, RuntimeFrameMap frames)
		{
			Id = id;
			Priority = priority;
			FrameOffset = frameOffset;
			AppearanceIdContains = appearanceIdContains;
			Seasons = seasons;
			Locations = locations;
			NpcNames = npcNames;
			Frames = frames;
		}
	}

	private sealed class RuntimeFrameMap
	{
		public int? Neutral { get; init; }

		public int? Happy { get; init; }

		public int? Content { get; init; }

		public int? Blush { get; init; }

		public int? Sad { get; init; }

		public int? Angry { get; init; }

		public int? Worried { get; init; }

		public int? Surprised { get; init; }
	}

	private readonly struct ResolutionContext(string appearanceId, string seasonToken, HashSet<string> locationTokens, HashSet<string> npcNameTokens)
	{
		public string AppearanceId { get; } = appearanceId;

		public string SeasonToken { get; } = seasonToken;

		public HashSet<string> LocationTokens { get; } = locationTokens;

		public HashSet<string> NpcNameTokens { get; } = npcNameTokens;
	}

	private const string BuiltInProfilesPath = "assets/portrait-emotion-profiles.json";

	private const string ContentPackProfilesPath = "content/portrait-profiles.json";

	private const string AssetsProfilesPath = "assets/portrait-profiles.json";

	private static readonly BindingFlags NpcFieldFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly FieldInfo? NpcLastAppearanceIdField = typeof(NPC).GetField("LastAppearanceId", NpcFieldFlags);

	private static readonly FieldInfo? NpcLastLocationNameForAppearanceField = typeof(NPC).GetField("LastLocationNameForAppearance", NpcFieldFlags);

	private readonly IModHelper _helper;

	private readonly IMonitor _monitor;

	private readonly string _hostModUniqueId;

	private readonly Dictionary<string, RuntimePortraitProfile> _profilesByToken = new Dictionary<string, RuntimePortraitProfile>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _aliasToToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly List<ValidationIssue> _validationIssues = new List<ValidationIssue>();

	public int LoadedContentPackCount { get; private set; }

	public int LoadedExternalProfileFileCount { get; private set; }

	public int ProfileCount => _profilesByToken.Count;

	public IReadOnlyList<ValidationIssue> ValidationIssues => _validationIssues;

	public PortraitEmotionProfileService(IModHelper helper, IMonitor monitor, string hostModUniqueId)
	{
		_helper = helper;
		_monitor = monitor;
		_hostModUniqueId = hostModUniqueId ?? string.Empty;
	}

	public void Reload(bool strictMode)
	{
		_profilesByToken.Clear();
		_aliasToToken.Clear();
		_validationIssues.Clear();
		LoadedContentPackCount = 0;
		LoadedExternalProfileFileCount = 0;
		PortraitEmotionProfilesFile portraitEmotionProfilesFile = _helper.Data.ReadJsonFile<PortraitEmotionProfilesFile>("assets/portrait-emotion-profiles.json");
		if (portraitEmotionProfilesFile == null)
		{
			_validationIssues.Add(Warning("_builtin", string.Empty, "assets/portrait-emotion-profiles.json", "W_PORTRAIT_BASE_MISSING", "Built-in portrait profile file 'assets/portrait-emotion-profiles.json' was not found."));
		}
		else
		{
			MergeProfiles(portraitEmotionProfilesFile, "_builtin", "assets/portrait-emotion-profiles.json", strictMode, replaceExisting: true);
		}
		IContentPack[] array = _helper.ContentPacks.GetOwned().OrderBy((IContentPack p) => p.Manifest.UniqueID, StringComparer.OrdinalIgnoreCase).ToArray();
		IContentPack[] array2 = array;
		foreach (IContentPack val in array2)
		{
			PortraitEmotionProfilesFile portraitEmotionProfilesFile2 = val.ReadJsonFile<PortraitEmotionProfilesFile>("content/portrait-profiles.json");
			if (portraitEmotionProfilesFile2 != null && portraitEmotionProfilesFile2.Npcs.Count != 0)
			{
				LoadedContentPackCount++;
				string sourceId = val.Manifest.UniqueID ?? string.Empty;
				MergeProfiles(portraitEmotionProfilesFile2, sourceId, "content/portrait-profiles.json", strictMode, replaceExisting: true);
			}
		}
		LoadExternalModProfiles(strictMode);
		_monitor.Log($"Portrait profile framework loaded contentPacks={LoadedContentPackCount}, externalProfileFiles={LoadedExternalProfileFileCount}, npcs={ProfileCount}, issues={_validationIssues.Count}.", (LogLevel)2);
	}

	private void LoadExternalModProfiles(bool strictMode)
	{
		string directoryPath = _helper.DirectoryPath;
		if (string.IsNullOrWhiteSpace(directoryPath))
		{
			return;
		}
		string text = TryGetParentDirectory(directoryPath);
		if (string.IsNullOrWhiteSpace(text) || !Directory.Exists(text))
		{
			return;
		}
		string b = NormalizePath(directoryPath);
		string[] directories = Directory.GetDirectories(text);
		foreach (string text2 in directories)
		{
			string a = NormalizePath(text2);
			if (!string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
			{
				string text3 = TryReadManifestContentPackForUniqueId(text2);
				if (string.IsNullOrWhiteSpace(text3) || string.IsNullOrWhiteSpace(_hostModUniqueId) || !string.Equals(text3, _hostModUniqueId, StringComparison.OrdinalIgnoreCase))
				{
					TryLoadExternalProfileFile(text2, "content/portrait-profiles.json", strictMode);
					TryLoadExternalProfileFile(text2, "assets/portrait-profiles.json", strictMode);
				}
			}
		}
	}

	private void TryLoadExternalProfileFile(string modDirectory, string relativePath, bool strictMode)
	{
		string path = Path.Combine(modDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));
		if (File.Exists(path))
		{
			PortraitEmotionProfilesFile portraitEmotionProfilesFile;
			try
			{
				portraitEmotionProfilesFile = JsonSerializer.Deserialize<PortraitEmotionProfilesFile>(File.ReadAllText(path));
			}
			catch (Exception ex)
			{
				string sourceId = TryReadManifestUniqueId(modDirectory) ?? new DirectoryInfo(modDirectory).Name;
				_validationIssues.Add(Warning(sourceId, string.Empty, relativePath, "W_PORTRAIT_PROFILE_PARSE_FAILED", "Failed to read '" + relativePath + "': " + ex.Message));
				return;
			}
			if (portraitEmotionProfilesFile != null && portraitEmotionProfilesFile.Npcs.Count != 0)
			{
				string sourceId2 = TryReadManifestUniqueId(modDirectory) ?? new DirectoryInfo(modDirectory).Name;
				MergeProfiles(portraitEmotionProfilesFile, sourceId2, relativePath, strictMode, replaceExisting: true);
				LoadedExternalProfileFileCount++;
			}
		}
	}

	private static string? TryReadManifestUniqueId(string modDirectory)
	{
		try
		{
			string path = Path.Combine(modDirectory, "manifest.json");
			if (!File.Exists(path))
			{
				return null;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			if (jsonDocument.RootElement.TryGetProperty("UniqueID", out var value) && value.ValueKind == JsonValueKind.String)
			{
				string text = value.GetString()?.Trim();
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string? TryReadManifestContentPackForUniqueId(string modDirectory)
	{
		try
		{
			string path = Path.Combine(modDirectory, "manifest.json");
			if (!File.Exists(path))
			{
				return null;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(path));
			if (!jsonDocument.RootElement.TryGetProperty("ContentPackFor", out var value) || value.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			if (value.TryGetProperty("UniqueID", out var value2) && value2.ValueKind == JsonValueKind.String)
			{
				string text = value2.GetString()?.Trim();
				if (!string.IsNullOrWhiteSpace(text))
				{
					return text;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static string NormalizePath(string? path)
	{
		string text = path ?? string.Empty;
		try
		{
			text = Path.GetFullPath(text);
		}
		catch
		{
		}
		return text.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
	}

	private static string? TryGetParentDirectory(string path)
	{
		try
		{
			return Directory.GetParent(path)?.FullName;
		}
		catch
		{
			return null;
		}
	}

	public bool TryResolveFrameIndex(NPC? npc, string? npcNameOrToken, string emotionKey, out int frameIndex, out string resolutionSource)
	{
		frameIndex = -1;
		resolutionSource = "none";
		if (!TryResolveProfile(npc, npcNameOrToken, out RuntimePortraitProfile profile))
		{
			return false;
		}
		string emotionKey2 = NormalizeEmotionKey(emotionKey);
		ResolutionContext context = BuildResolutionContext(npc, npcNameOrToken);
		RuntimePortraitVariant runtimePortraitVariant = ResolveBestVariant(profile, context);
		if (runtimePortraitVariant != null)
		{
			if (TryResolveEmotionFrame(runtimePortraitVariant.Frames, emotionKey2, out frameIndex))
			{
				resolutionSource = "variant:" + runtimePortraitVariant.Id;
				return true;
			}
			if (TryResolveEmotionFrame(profile.DefaultFrames, emotionKey2, out var frameIndex2))
			{
				int num = frameIndex2 + runtimePortraitVariant.FrameOffset;
				if (num >= 0)
				{
					frameIndex = num;
					resolutionSource = "variant_offset:" + runtimePortraitVariant.Id;
					return true;
				}
			}
		}
		if (TryResolveEmotionFrame(profile.DefaultFrames, emotionKey2, out frameIndex))
		{
			resolutionSource = "default:" + profile.Token;
			return true;
		}
		return false;
	}

	public string BuildProfileDebugDump(string? npcNameOrToken)
	{
		if (string.IsNullOrWhiteSpace(npcNameOrToken))
		{
			return "PortraitProfile: name/token is required.";
		}
		if (!TryResolveProfile(null, npcNameOrToken, out RuntimePortraitProfile profile))
		{
			return "PortraitProfile: no profile found for '" + npcNameOrToken + "'.";
		}
		string value = ((profile.Variants.Count == 0) ? "none" : string.Join(", ", profile.Variants.Select((RuntimePortraitVariant v) => $"{v.Id}(priority={v.Priority},offset={v.FrameOffset})")));
		return $"PortraitProfile[{profile.Token}] source={profile.SourceId} aliases={string.Join(", ", profile.Aliases)} variants={value}.";
	}

	private void MergeProfiles(PortraitEmotionProfilesFile file, string sourceId, string sourcePath, bool strictMode, bool replaceExisting)
	{
		foreach (var (text2, npcPortraitProfileEntry2) in file.Npcs)
		{
			string text3 = TextTokenUtility.NormalizeToken(text2);
			if (string.IsNullOrWhiteSpace(text3))
			{
				_validationIssues.Add(Error(sourceId, text2, sourcePath, "E_PORTRAIT_NPC_TOKEN_INVALID", "Portrait profile NPC token is missing or invalid."));
				continue;
			}
			if (npcPortraitProfileEntry2 == null)
			{
				_validationIssues.Add(Error(sourceId, text3, sourcePath, "E_PORTRAIT_NPC_ENTRY_NULL", "Portrait profile entry is null."));
				continue;
			}
			RuntimeFrameMap runtimeFrameMap = NormalizeFrameMap(npcPortraitProfileEntry2.DefaultFrames ?? new PortraitEmotionFrameMap(), sourceId, text3, sourcePath, strictMode, "default");
			if (strictMode && !runtimeFrameMap.Neutral.HasValue)
			{
				_validationIssues.Add(Error(sourceId, text3, sourcePath, "E_PORTRAIT_NEUTRAL_REQUIRED", "Strict mode requires a neutral frame in DefaultFrames."));
				continue;
			}
			List<RuntimePortraitVariant> variants = NormalizeVariants(npcPortraitProfileEntry2.Variants, sourceId, text3, sourcePath, strictMode);
			if (replaceExisting && _profilesByToken.ContainsKey(text3))
			{
				_validationIssues.Add(Warning(sourceId, text3, sourcePath, "W_PORTRAIT_PROFILE_OVERRIDE", "Portrait profile token '" + text3 + "' overrides a previously loaded profile."));
			}
			string[] array = (from a in npcPortraitProfileEntry2.Aliases.Append(text3).Select(TextTokenUtility.NormalizeToken)
				where !string.IsNullOrWhiteSpace(a)
				select a).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
			RuntimePortraitProfile value = new RuntimePortraitProfile(text3, sourceId, sourcePath, array, runtimeFrameMap, variants);
			_profilesByToken[text3] = value;
			string[] array2 = array;
			foreach (string text4 in array2)
			{
				if (_aliasToToken.TryGetValue(text4, out string value2) && !string.Equals(value2, text3, StringComparison.OrdinalIgnoreCase))
				{
					_validationIssues.Add(Warning(sourceId, text3, sourcePath, "W_PORTRAIT_ALIAS_OVERRIDE", $"Alias '{text4}' was remapped from '{value2}' to '{text3}'."));
				}
				_aliasToToken[text4] = text3;
			}
		}
	}

	private List<RuntimePortraitVariant> NormalizeVariants(IReadOnlyList<PortraitVariantProfileEntry>? rawVariants, string sourceId, string token, string sourcePath, bool strictMode)
	{
		List<RuntimePortraitVariant> list = new List<RuntimePortraitVariant>();
		if (rawVariants == null || rawVariants.Count == 0)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (int i = 0; i < rawVariants.Count; i++)
		{
			PortraitVariantProfileEntry portraitVariantProfileEntry = rawVariants[i] ?? new PortraitVariantProfileEntry();
			string text = (string.IsNullOrWhiteSpace(portraitVariantProfileEntry.Id) ? $"variant_{i + 1}" : TextTokenUtility.NormalizeToken(portraitVariantProfileEntry.Id));
			if (!hashSet.Add(text))
			{
				_validationIssues.Add(Error(sourceId, token, sourcePath, "E_PORTRAIT_VARIANT_DUPLICATE_ID", $"Duplicate variant id '{portraitVariantProfileEntry.Id}' in portrait profile '{token}'."));
				continue;
			}
			RuntimeFrameMap frames = NormalizeFrameMap(portraitVariantProfileEntry.Frames ?? new PortraitEmotionFrameMap(), sourceId, token, sourcePath, strictMode, "variant:" + text);
			List<string> list2 = NormalizeStringList(portraitVariantProfileEntry.AppearanceIdContains, preserveText: true);
			List<string> list3 = NormalizeStringList(portraitVariantProfileEntry.Seasons, preserveText: false);
			List<string> list4 = NormalizeStringList(portraitVariantProfileEntry.Locations, preserveText: false);
			List<string> list5 = NormalizeStringList(portraitVariantProfileEntry.NpcNames, preserveText: false);
			if (list2.Count <= 0 && list3.Count <= 0 && list4.Count <= 0 && list5.Count <= 0)
			{
				_validationIssues.Add(Warning(sourceId, token, sourcePath, "W_PORTRAIT_VARIANT_BROAD", "Variant '" + text + "' has no selector constraints and will match all contexts."));
			}
			list.Add(new RuntimePortraitVariant(text, portraitVariantProfileEntry.Priority, portraitVariantProfileEntry.FrameOffset, list2, list3, list4, list5, frames));
		}
		return list;
	}

	private RuntimeFrameMap NormalizeFrameMap(PortraitEmotionFrameMap raw, string sourceId, string npcToken, string sourcePath, bool strictMode, string scope)
	{
		RuntimeFrameMap runtimeFrameMap = new RuntimeFrameMap
		{
			Neutral = NormalizeFrameValue(raw.Neutral, "Neutral", sourceId, npcToken, sourcePath, scope),
			Happy = NormalizeFrameValue(raw.Happy, "Happy", sourceId, npcToken, sourcePath, scope),
			Content = NormalizeFrameValue(raw.Content, "Content", sourceId, npcToken, sourcePath, scope),
			Blush = NormalizeFrameValue(raw.Blush, "Blush", sourceId, npcToken, sourcePath, scope),
			Sad = NormalizeFrameValue(raw.Sad, "Sad", sourceId, npcToken, sourcePath, scope),
			Angry = NormalizeFrameValue(raw.Angry, "Angry", sourceId, npcToken, sourcePath, scope),
			Worried = NormalizeFrameValue(raw.Worried, "Worried", sourceId, npcToken, sourcePath, scope),
			Surprised = NormalizeFrameValue(raw.Surprised, "Surprised", sourceId, npcToken, sourcePath, scope)
		};
		if (strictMode && !runtimeFrameMap.Neutral.HasValue && !runtimeFrameMap.Happy.HasValue && !runtimeFrameMap.Content.HasValue && !runtimeFrameMap.Blush.HasValue && !runtimeFrameMap.Sad.HasValue && !runtimeFrameMap.Angry.HasValue && !runtimeFrameMap.Worried.HasValue && !runtimeFrameMap.Surprised.HasValue)
		{
			_validationIssues.Add(Error(sourceId, npcToken, sourcePath, "E_PORTRAIT_FRAMESET_EMPTY", $"Frame set '{scope}' for '{npcToken}' does not define any frame indices."));
		}
		return runtimeFrameMap;
	}

	private int? NormalizeFrameValue(int? value, string emotionName, string sourceId, string npcToken, string sourcePath, string scope)
	{
		if (!value.HasValue)
		{
			return null;
		}
		if (value.Value < 0)
		{
			_validationIssues.Add(Error(sourceId, npcToken, sourcePath, "E_PORTRAIT_FRAME_INVALID", $"Frame index for emotion '{emotionName}' in '{scope}' must be >= 0."));
			return null;
		}
		return value.Value;
	}

	private bool TryResolveProfile(NPC? npc, string? npcNameOrToken, out RuntimePortraitProfile profile)
	{
		profile = null;
		List<string> list = new List<string>();
		AddCandidate(list, npcNameOrToken);
		AddCandidate(list, (npc != null) ? ((Character)npc).Name : null);
		AddCandidate(list, (npc != null) ? ((Character)npc).displayName : null);
		foreach (string item in list)
		{
			if (_profilesByToken.TryGetValue(item, out RuntimePortraitProfile value) && value != null)
			{
				profile = value;
				return true;
			}
			if (_aliasToToken.TryGetValue(item, out string value2) && !string.IsNullOrWhiteSpace(value2) && _profilesByToken.TryGetValue(value2, out RuntimePortraitProfile value3) && value3 != null)
			{
				profile = value3;
				return true;
			}
		}
		return false;
	}

	private RuntimePortraitVariant? ResolveBestVariant(RuntimePortraitProfile profile, ResolutionContext context)
	{
		RuntimePortraitVariant runtimePortraitVariant = null;
		int num = int.MinValue;
		int num2 = int.MinValue;
		string strB = string.Empty;
		foreach (RuntimePortraitVariant variant in profile.Variants)
		{
			if (TryScoreVariant(variant, context, out var score) && (runtimePortraitVariant == null || score > num || (score == num && variant.Priority > num2) || (score == num && variant.Priority == num2 && string.CompareOrdinal(variant.Id, strB) < 0)))
			{
				runtimePortraitVariant = variant;
				num = score;
				num2 = variant.Priority;
				strB = variant.Id;
			}
		}
		return runtimePortraitVariant;
	}

	private static bool TryScoreVariant(RuntimePortraitVariant variant, ResolutionContext context, out int score)
	{
		score = 0;
		if (variant.AppearanceIdContains.Count > 0)
		{
			if (string.IsNullOrWhiteSpace(context.AppearanceId))
			{
				return false;
			}
			if (!variant.AppearanceIdContains.Any((string fragment) => context.AppearanceId.Contains(fragment, StringComparison.OrdinalIgnoreCase)))
			{
				return false;
			}
			score += 8;
		}
		if (variant.Seasons.Count > 0)
		{
			if (string.IsNullOrWhiteSpace(context.SeasonToken) || !variant.Seasons.Contains(context.SeasonToken, StringComparer.OrdinalIgnoreCase))
			{
				return false;
			}
			score += 2;
		}
		if (variant.Locations.Count > 0)
		{
			if (!context.LocationTokens.Any((string loc) => variant.Locations.Contains(loc, StringComparer.OrdinalIgnoreCase)))
			{
				return false;
			}
			score += 4;
		}
		if (variant.NpcNames.Count > 0)
		{
			if (!context.NpcNameTokens.Any((string name) => variant.NpcNames.Contains(name, StringComparer.OrdinalIgnoreCase)))
			{
				return false;
			}
			score++;
		}
		return true;
	}

	private static bool TryResolveEmotionFrame(RuntimeFrameMap frameMap, string emotionKey, out int frameIndex)
	{
		foreach (string emotionFallbackKey in GetEmotionFallbackKeys(emotionKey))
		{
			if (!TryGetEmotionFrameExact(frameMap, emotionFallbackKey, out frameIndex) || frameIndex < 0)
			{
				continue;
			}
			return true;
		}
		frameIndex = -1;
		return false;
	}

	private static bool TryGetEmotionFrameExact(RuntimeFrameMap map, string normalizedEmotion, out int frameIndex)
	{
		if (1 == 0)
		{
		}
		int num = normalizedEmotion switch
		{
			"neutral" => map.Neutral ?? (-1), 
			"happy" => map.Happy ?? (-1), 
			"content" => map.Content ?? (-1), 
			"blush" => map.Blush ?? (-1), 
			"sad" => map.Sad ?? (-1), 
			"angry" => map.Angry ?? (-1), 
			"worried" => map.Worried ?? (-1), 
			"surprised" => map.Surprised ?? (-1), 
			_ => -1, 
		};
		if (1 == 0)
		{
		}
		frameIndex = num;
		return frameIndex >= 0;
	}

	private static IEnumerable<string> GetEmotionFallbackKeys(string normalizedEmotion)
	{
		yield return normalizedEmotion;
		if (normalizedEmotion.Equals("worried", StringComparison.Ordinal))
		{
			yield return "sad";
		}
		else if (normalizedEmotion.Equals("blush", StringComparison.Ordinal))
		{
			yield return "content";
			yield return "happy";
		}
		else if (normalizedEmotion.Equals("content", StringComparison.Ordinal))
		{
			yield return "happy";
		}
		if (!normalizedEmotion.Equals("neutral", StringComparison.Ordinal))
		{
			yield return "neutral";
		}
	}

	private static ResolutionContext BuildResolutionContext(NPC? npc, string? npcNameOrToken)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		AddCandidate(hashSet, npcNameOrToken);
		AddCandidate(hashSet, (npc != null) ? ((Character)npc).Name : null);
		AddCandidate(hashSet, (npc != null) ? ((Character)npc).displayName : null);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		object raw;
		if (npc == null)
		{
			raw = null;
		}
		else
		{
			GameLocation currentLocation = ((Character)npc).currentLocation;
			raw = ((currentLocation != null) ? currentLocation.Name : null);
		}
		AddCandidate(hashSet2, (string?)raw);
		GameLocation currentLocation2 = Game1.currentLocation;
		AddCandidate(hashSet2, (currentLocation2 != null) ? currentLocation2.Name : null);
		AddCandidate(hashSet2, ReadNpcFieldAsString(npc, NpcLastLocationNameForAppearanceField));
		string text = ReadNpcFieldAsString(npc, NpcLastAppearanceIdField) ?? string.Empty;
		text = text.Trim().ToLowerInvariant();
		string seasonToken = TextTokenUtility.NormalizeToken(Game1.currentSeason);
		return new ResolutionContext(text, seasonToken, hashSet2, hashSet);
	}

	private static string? ReadNpcFieldAsString(NPC? npc, FieldInfo? field)
	{
		if (npc == null || (object)field == null)
		{
			return null;
		}
		try
		{
			return field.GetValue(npc)?.ToString();
		}
		catch
		{
			return null;
		}
	}

	private static List<string> NormalizeStringList(IEnumerable<string>? rawValues, bool preserveText)
	{
		if (rawValues == null)
		{
			return new List<string>();
		}
		return (from v in rawValues
			where !string.IsNullOrWhiteSpace(v)
			select preserveText ? v.Trim().ToLowerInvariant() : TextTokenUtility.NormalizeToken(v) into v
			where !string.IsNullOrWhiteSpace(v)
			select v).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static void AddCandidate(ICollection<string> values, string? raw)
	{
		string text = TextTokenUtility.NormalizeToken(raw);
		if (!string.IsNullOrWhiteSpace(text))
		{
			values.Add(text);
		}
	}

	private static string NormalizeEmotionKey(string rawEmotion)
	{
		string text = TextTokenUtility.NormalizeToken(rawEmotion);
		if (1 == 0)
		{
		}
		string result;
		switch (text)
		{
		case "calm":
			result = "neutral";
			break;
		case "glad":
			result = "happy";
			break;
		case "cheerful":
			result = "happy";
			break;
		case "smile":
			result = "happy";
			break;
		case "blush":
			result = "blush";
			break;
		case "blushes":
			result = "blush";
			break;
		case "blushing":
			result = "blush";
			break;
		case "bashful":
			result = "blush";
			break;
		case "flustered":
			result = "blush";
			break;
		case "shy":
			result = "blush";
			break;
		case "down":
			result = "sad";
			break;
		case "unhappy":
			result = "sad";
			break;
		case "mad":
			result = "angry";
			break;
		case "annoyed":
			result = "angry";
			break;
		case "frustrated":
			result = "angry";
			break;
		case "shock":
			result = "surprised";
			break;
		case "concerned":
			result = "worried";
			break;
		case "nervous":
			result = "worried";
			break;
		case "anxious":
			result = "worried";
			break;
		case "unsure":
			result = "worried";
			break;
		case "pensive":
			result = "worried";
			break;
		case "thoughtful":
			result = "worried";
			break;
		case "contemplative":
			result = "worried";
			break;
		default:
		{
			if (1 == 0)
			{
			}
			string text2;
			switch (text)
			{
			case "neutral":
			case "happy":
			case "content":
			case "blush":
			case "sad":
			case "angry":
			case "worried":
			case "surprised":
				text2 = text;
				break;
			default:
				text2 = "neutral";
				break;
			}
			if (1 == 0)
			{
			}
			result = text2;
			break;
		}
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private static ValidationIssue Error(string sourceId, string npcId, string sourcePath, string code, string message)
	{
		return new ValidationIssue
		{
			Severity = ValidationSeverity.Error,
			Code = code,
			Message = message,
			PackId = sourceId,
			NpcId = npcId,
			SourcePath = sourcePath
		};
	}

	private static ValidationIssue Warning(string sourceId, string npcId, string sourcePath, string code, string message)
	{
		return new ValidationIssue
		{
			Severity = ValidationSeverity.Warning,
			Code = code,
			Message = message,
			PackId = sourceId,
			NpcId = npcId,
			SourcePath = sourcePath
		};
	}
}
