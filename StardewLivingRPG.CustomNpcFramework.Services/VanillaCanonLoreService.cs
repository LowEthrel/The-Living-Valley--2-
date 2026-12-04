using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.CustomNpcFramework.Utilities;
using StardewModdingAPI;

namespace StardewLivingRPG.CustomNpcFramework.Services;

internal sealed class VanillaCanonLoreService
{
	private sealed record VanillaLoreRecord(string Token, string DisplayName, NpcLoreEntry Lore);

	private const string SourcePath = "assets/vanilla-canon-lore.json";

	private const string SourceId = "vanilla-canon";

	private static readonly Regex[] StyleWarningPatterns = new Regex[5]
	{
		new Regex("as an ai", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("language model", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("out of character", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("game mechanic", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant),
		new Regex("assistant", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant)
	};

	private readonly IModHelper _helper;

	private readonly IMonitor _monitor;

	private readonly CanonBaselineService _canonBaseline;

	private readonly Func<string> _localeResolver;

	private readonly Dictionary<string, VanillaLoreRecord> _recordsByToken = new Dictionary<string, VanillaLoreRecord>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _aliasToToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _locationLoreByToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly List<ValidationIssue> _validationIssues = new List<ValidationIssue>();

	public IReadOnlyList<ValidationIssue> ValidationIssues => _validationIssues;

	public int RecordCount => _recordsByToken.Count;

	public VanillaCanonLoreService(IModHelper helper, IMonitor monitor, CanonBaselineService canonBaseline, Func<string> localeResolver)
	{
		_helper = helper;
		_monitor = monitor;
		_canonBaseline = canonBaseline;
		_localeResolver = localeResolver;
	}

	public void Reload(bool strictCanonValidation)
	{
		_recordsByToken.Clear();
		_aliasToToken.Clear();
		_locationLoreByToken.Clear();
		_validationIssues.Clear();
		NpcLoreFile npcLoreFile = _helper.Data.ReadJsonFile<NpcLoreFile>("assets/vanilla-canon-lore.json");
		if (npcLoreFile == null)
		{
			_validationIssues.Add(Error(string.Empty, "E_VANILLA_LORE_FILE_MISSING", "Missing or unreadable assets/vanilla-canon-lore.json."));
			_monitor.Log("Could not load assets/vanilla-canon-lore.json; vanilla canon prompt injection will be limited.", (LogLevel)3);
			return;
		}
		string locale = ResolveLocale();
		NpcLoreFile loreFile = MergeLocaleOverlay(npcLoreFile, locale);
		BuildRecords(loreFile, strictCanonValidation);
		_monitor.Log($"Vanilla canon lore loaded: npcs={_recordsByToken.Count}, locations={_locationLoreByToken.Count}, issues={_validationIssues.Count}.", (LogLevel)2);
	}

	public string BuildLorePromptBlock(string? npcName, string? locationName, string contextTag)
	{
		bool flag = TryResolveRecord(npcName, out VanillaLoreRecord record);
		string locationLore = GetLocationLore(locationName);
		if (!flag && string.IsNullOrWhiteSpace(locationLore))
		{
			return string.Empty;
		}
		List<string> list = new List<string>
		{
			"VANILLA_CANON_RULE: Follow VANILLA_NPC_LORE and VANILLA_LOCATION_LORE exactly when provided.",
			"VANILLA_CANON_CONTEXT: " + TextTokenUtility.TrimForPrompt(contextTag, 32) + "."
		};
		if (flag)
		{
			string value = ((record.Lore.TimelineAnchors.Count == 0) ? "none" : string.Join(", ", record.Lore.TimelineAnchors.Take(5)));
			string value2 = ((record.Lore.TiesToNpcs.Count == 0) ? "none" : string.Join(", ", record.Lore.TiesToNpcs.Take(6)));
			string value3 = ((record.Lore.KnownLocations.Count == 0) ? "none" : string.Join(", ", record.Lore.KnownLocations.Take(6)));
			string value4 = ((record.Lore.ForbiddenClaims.Count == 0) ? "none" : string.Join(" | ", record.Lore.ForbiddenClaims.Take(4)));
			list.Add($"VANILLA_NPC_LORE[{record.DisplayName}]: role={TextTokenUtility.TrimForPrompt(record.Lore.Role, 140)}; persona={TextTokenUtility.TrimForPrompt(record.Lore.Persona, 140)}; speech={TextTokenUtility.TrimForPrompt(record.Lore.Speech, 140)}; ties={TextTokenUtility.TrimForPrompt(record.Lore.Ties, 180)}; boundaries={TextTokenUtility.TrimForPrompt(record.Lore.Boundaries, 180)}; known_locations={TextTokenUtility.TrimForPrompt(value3, 120)}; timeline={TextTokenUtility.TrimForPrompt(value, 110)}; ties_to_npcs={TextTokenUtility.TrimForPrompt(value2, 120)}; forbidden_claims={TextTokenUtility.TrimForPrompt(value4, 200)}.");
		}
		if (!string.IsNullOrWhiteSpace(locationLore))
		{
			list.Add("VANILLA_LOCATION_LORE: " + TextTokenUtility.TrimForPrompt(locationLore, 220) + ".");
		}
		return string.Join(" ", list);
	}

	public string BuildReferencedNpcLorePromptBlock(string? playerText, string? speakingNpcName = null, int maxMatches = 2)
	{
		if (string.IsNullOrWhiteSpace(playerText) || _recordsByToken.Count == 0)
		{
			return string.Empty;
		}
		List<VanillaLoreRecord> list = FindReferencedRecords(playerText, speakingNpcName, maxMatches);
		if (list.Count == 0)
		{
			return string.Empty;
		}
		List<string> list2 = new List<string> { "VANILLA_CANON_REFERENCE_RULE: For referenced vanilla NPCs, do not contradict explicit family/job/canon constraints. If uncertain, answer partially without contradiction.", "VANILLA_RELATIONSHIP_RULE: Do not infer romance from two vanilla NPCs simply being seen together; honor family and household ties first." };
		foreach (VanillaLoreRecord item in list)
		{
			string value = ((item.Lore.ForbiddenClaims.Count == 0) ? "none" : string.Join(" | ", item.Lore.ForbiddenClaims.Take(3)));
			list2.Add($"VANILLA_NPC_REFERENCE_LORE[{item.DisplayName}]: role={TextTokenUtility.TrimForPrompt(item.Lore.Role, 120)}; persona={TextTokenUtility.TrimForPrompt(item.Lore.Persona, 120)}; ties={TextTokenUtility.TrimForPrompt(item.Lore.Ties, 140)}; boundaries={TextTokenUtility.TrimForPrompt(item.Lore.Boundaries, 140)}; forbidden_claims={TextTokenUtility.TrimForPrompt(value, 180)}.");
		}
		return string.Join(" ", list2);
	}

	public string BuildLoreDebugDump(string npcNameOrToken)
	{
		if (!TryResolveRecord(npcNameOrToken, out VanillaLoreRecord record) || (object)record == null)
		{
			return "VanillaCanonLore: no lore entry found for '" + npcNameOrToken + "'.";
		}
		return $"VanillaCanonLore[{record.DisplayName}] token={record.Token} timeline={string.Join(", ", record.Lore.TimelineAnchors)} locations={string.Join(", ", record.Lore.KnownLocations)} ties_to_npcs={string.Join(", ", record.Lore.TiesToNpcs)} forbidden_claims={string.Join(" | ", record.Lore.ForbiddenClaims)}";
	}

	private void BuildRecords(NpcLoreFile loreFile, bool strictCanonValidation)
	{
		HashSet<string> canonLocationTokens = _canonBaseline.CanonLocationTokens;
		HashSet<string> timelineAnchors = _canonBaseline.TimelineAnchors;
		string key;
		foreach (KeyValuePair<string, NpcLoreEntry> npc in loreFile.Npcs)
		{
			npc.Deconstruct(out key, out var value);
			string text = key;
			NpcLoreEntry npcLoreEntry = value;
			string token = TextTokenUtility.NormalizeToken(text);
			if (string.IsNullOrWhiteSpace(token))
			{
				_validationIssues.Add(Error(string.Empty, "E_VANILLA_NPC_TOKEN_INVALID", "Lore key '" + text + "' is invalid."));
				continue;
			}
			if (_recordsByToken.ContainsKey(token))
			{
				_validationIssues.Add(Error(token, "E_VANILLA_NPC_TOKEN_DUPLICATE", "Duplicate vanilla lore token '" + token + "'."));
				continue;
			}
			if (strictCanonValidation && !_canonBaseline.CanonNpcTokens.Contains(token))
			{
				_validationIssues.Add(Error(token, "E_VANILLA_NPC_UNKNOWN", "Vanilla lore npc '" + text + "' is not listed in canon baseline."));
				continue;
			}
			NpcLoreEntry lore = NormalizeLoreEntry(npcLoreEntry ?? new NpcLoreEntry());
			ValidateLoreEntry(token, lore, canonLocationTokens, timelineAnchors, strictCanonValidation);
			if (!_validationIssues.Any((ValidationIssue issue) => issue.Severity == ValidationSeverity.Error && issue.NpcId.Equals(token, StringComparison.OrdinalIgnoreCase)))
			{
				string text2 = (string.IsNullOrWhiteSpace(text) ? token : text.Trim());
				VanillaLoreRecord value2 = new VanillaLoreRecord(token, text2, lore);
				_recordsByToken[token] = value2;
				RegisterAlias(token, token);
				RegisterAlias(text2, token);
			}
		}
		foreach (KeyValuePair<string, string> location in loreFile.Locations)
		{
			location.Deconstruct(out key, out var value3);
			string text3 = key;
			string text4 = value3;
			string text5 = TextTokenUtility.NormalizeToken(text3);
			string value4 = TextTokenUtility.CompactWhitespace(text4);
			if (!string.IsNullOrWhiteSpace(text5) && !string.IsNullOrWhiteSpace(value4))
			{
				if (strictCanonValidation && !_canonBaseline.CanonLocationTokens.Contains(text5))
				{
					_validationIssues.Add(Error(string.Empty, "E_VANILLA_LOCATION_UNKNOWN", "Location lore token '" + text3 + "' is not in canon baseline."));
				}
				else
				{
					_locationLoreByToken[text5] = value4;
				}
			}
		}
	}

	private static NpcLoreEntry NormalizeLoreEntry(NpcLoreEntry raw)
	{
		return new NpcLoreEntry
		{
			Role = TextTokenUtility.CompactWhitespace(raw.Role),
			Persona = TextTokenUtility.CompactWhitespace(raw.Persona),
			Speech = TextTokenUtility.CompactWhitespace(raw.Speech),
			Ties = TextTokenUtility.CompactWhitespace(raw.Ties),
			Boundaries = TextTokenUtility.CompactWhitespace(raw.Boundaries),
			TimelineAnchors = NormalizeList(raw.TimelineAnchors),
			KnownLocations = NormalizeList(raw.KnownLocations),
			TiesToNpcs = NormalizeList(raw.TiesToNpcs),
			ForbiddenClaims = NormalizeList(raw.ForbiddenClaims)
		};
	}

	private void ValidateLoreEntry(string npcToken, NpcLoreEntry lore, HashSet<string> allowedLocations, HashSet<string> allowedTimelineAnchors, bool strictCanonValidation)
	{
		ValidateRequiredLoreText(npcToken, "Role", lore.Role);
		ValidateRequiredLoreText(npcToken, "Persona", lore.Persona);
		ValidateRequiredLoreText(npcToken, "Speech", lore.Speech);
		ValidateRequiredLoreText(npcToken, "Ties", lore.Ties);
		ValidateRequiredLoreText(npcToken, "Boundaries", lore.Boundaries);
		ValidateStyleWarnings(npcToken, "Role", lore.Role);
		ValidateStyleWarnings(npcToken, "Persona", lore.Persona);
		ValidateStyleWarnings(npcToken, "Speech", lore.Speech);
		ValidateStyleWarnings(npcToken, "Ties", lore.Ties);
		ValidateStyleWarnings(npcToken, "Boundaries", lore.Boundaries);
		if (!strictCanonValidation)
		{
			return;
		}
		foreach (string knownLocation in lore.KnownLocations)
		{
			string text = TextTokenUtility.NormalizeToken(knownLocation);
			if (!string.IsNullOrWhiteSpace(text) && !allowedLocations.Contains(text))
			{
				_validationIssues.Add(Error(npcToken, "E_VANILLA_NPC_LOCATION_UNKNOWN", "KnownLocations entry '" + knownLocation + "' is not in canon baseline."));
			}
		}
		foreach (string timelineAnchor in lore.TimelineAnchors)
		{
			string text2 = TextTokenUtility.NormalizeToken(timelineAnchor);
			if (!string.IsNullOrWhiteSpace(text2) && !allowedTimelineAnchors.Contains(text2))
			{
				_validationIssues.Add(Error(npcToken, "E_VANILLA_TIMELINE_ANCHOR_UNKNOWN", "TimelineAnchors entry '" + timelineAnchor + "' is not in canon baseline."));
			}
		}
		foreach (string forbiddenClaimPattern in _canonBaseline.ForbiddenClaimPatterns)
		{
			if (!string.IsNullOrWhiteSpace(forbiddenClaimPattern) && (ContainsPattern(lore.Role, forbiddenClaimPattern) || ContainsPattern(lore.Persona, forbiddenClaimPattern) || ContainsPattern(lore.Speech, forbiddenClaimPattern) || ContainsPattern(lore.Ties, forbiddenClaimPattern) || ContainsPattern(lore.Boundaries, forbiddenClaimPattern)))
			{
				_validationIssues.Add(Error(npcToken, "E_VANILLA_CANON_PATTERN_MATCH", "Lore text matched forbidden canon pattern '" + forbiddenClaimPattern + "'."));
			}
		}
	}

	private void ValidateRequiredLoreText(string npcToken, string field, string value)
	{
		if (value.Length < 12)
		{
			_validationIssues.Add(new ValidationIssue
			{
				Severity = ValidationSeverity.Error,
				Code = "E_VANILLA_LORE_FIELD_TOO_SHORT",
				Message = field + " must be at least 12 characters for stable roleplay grounding.",
				PackId = "vanilla-canon",
				NpcId = npcToken,
				SourcePath = "assets/vanilla-canon-lore.json"
			});
		}
	}

	private void ValidateStyleWarnings(string npcToken, string field, string value)
	{
		if (value.Length < 32)
		{
			_validationIssues.Add(new ValidationIssue
			{
				Severity = ValidationSeverity.Warning,
				Code = "W_VANILLA_STYLE_DETAIL_THIN",
				Message = field + " is short and may reduce grounding quality.",
				PackId = "vanilla-canon",
				NpcId = npcToken,
				SourcePath = "assets/vanilla-canon-lore.json"
			});
		}
		Regex[] styleWarningPatterns = StyleWarningPatterns;
		foreach (Regex regex in styleWarningPatterns)
		{
			if (regex.IsMatch(value))
			{
				_validationIssues.Add(new ValidationIssue
				{
					Severity = ValidationSeverity.Warning,
					Code = "W_VANILLA_STYLE_META_LANGUAGE",
					Message = $"{field} contains meta language ('{regex}').",
					PackId = "vanilla-canon",
					NpcId = npcToken,
					SourcePath = "assets/vanilla-canon-lore.json"
				});
			}
		}
	}

	private bool TryResolveRecord(string? rawName, out VanillaLoreRecord? record)
	{
		record = null;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return false;
		}
		string text = TextTokenUtility.NormalizeToken(rawName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (_recordsByToken.TryGetValue(text, out record))
		{
			return true;
		}
		if (_aliasToToken.TryGetValue(text, out string value) && _recordsByToken.TryGetValue(value, out record))
		{
			return true;
		}
		return false;
	}

	private string GetLocationLore(string? rawLocationName)
	{
		if (string.IsNullOrWhiteSpace(rawLocationName))
		{
			return string.Empty;
		}
		string text = TextTokenUtility.NormalizeToken(rawLocationName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		if (_locationLoreByToken.TryGetValue(text, out string value))
		{
			return value;
		}
		foreach (var (text4, result) in _locationLoreByToken.OrderByDescending((KeyValuePair<string, string> kv) => kv.Key.Length))
		{
			if (text.Contains(text4, StringComparison.OrdinalIgnoreCase) || text4.Contains(text, StringComparison.OrdinalIgnoreCase))
			{
				return result;
			}
		}
		return string.Empty;
	}

	private List<VanillaLoreRecord> FindReferencedRecords(string text, string? speakingNpcName, int maxMatches)
	{
		List<VanillaLoreRecord> list = new List<VanillaLoreRecord>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string text2 = TextTokenUtility.NormalizeToken(speakingNpcName);
		foreach (string item in _aliasToToken.Keys.OrderByDescending((string k) => k.Length))
		{
			if (TextTokenUtility.ContainsToken(text, item) && _aliasToToken.TryGetValue(item, out string value) && hashSet.Add(value) && (string.IsNullOrWhiteSpace(text2) || !text2.Equals(value, StringComparison.OrdinalIgnoreCase)) && _recordsByToken.TryGetValue(value, out VanillaLoreRecord value2))
			{
				list.Add(value2);
				if (list.Count >= Math.Max(1, maxMatches))
				{
					break;
				}
			}
		}
		return list;
	}

	private static List<string> NormalizeList(List<string>? raw)
	{
		if (raw == null || raw.Count == 0)
		{
			return new List<string>();
		}
		return (from value in raw
			where !string.IsNullOrWhiteSpace(value)
			select TextTokenUtility.CompactWhitespace(value) into value
			where !string.IsNullOrWhiteSpace(value)
			select value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static bool ContainsPattern(string text, string pattern)
	{
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(pattern))
		{
			return false;
		}
		return Regex.IsMatch(text, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	private void RegisterAlias(string rawAlias, string npcToken)
	{
		string text = TextTokenUtility.NormalizeToken(rawAlias);
		if (!string.IsNullOrWhiteSpace(text))
		{
			_aliasToToken[text] = npcToken;
		}
	}

	private NpcLoreFile MergeLocaleOverlay(NpcLoreFile baseLore, string locale)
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
			string text = "i18n/vanilla-canon-lore." + item + ".json";
			NpcLoreFile npcLoreFile2 = _helper.Data.ReadJsonFile<NpcLoreFile>(text);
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

	private string ResolveLocale()
	{
		try
		{
			return _localeResolver();
		}
		catch
		{
			return "en";
		}
	}

	private static ValidationIssue Error(string npcToken, string code, string message)
	{
		return new ValidationIssue
		{
			Severity = ValidationSeverity.Error,
			Code = code,
			Message = message,
			PackId = "vanilla-canon",
			NpcId = npcToken,
			SourcePath = "assets/vanilla-canon-lore.json"
		};
	}
}
