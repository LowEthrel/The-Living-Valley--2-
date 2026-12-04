using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.CustomNpcFramework.Utilities;

namespace StardewLivingRPG.CustomNpcFramework.Services;

internal sealed class NpcRegistry
{
	private readonly Dictionary<string, FrameworkNpcRecord> _npcsByToken = new Dictionary<string, FrameworkNpcRecord>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _aliasToNpcToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _locationLoreByToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, LoveLanguageNpcConfig> _romanceLlmByToken = new Dictionary<string, LoveLanguageNpcConfig>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, NpcActivityContextConfig> _activityContextByToken = new Dictionary<string, NpcActivityContextConfig>(StringComparer.OrdinalIgnoreCase);

	public IReadOnlyDictionary<string, FrameworkNpcRecord> NpcsByToken => _npcsByToken;

	public IReadOnlyDictionary<string, string> LocationLoreByToken => _locationLoreByToken;

	public IReadOnlyDictionary<string, LoveLanguageNpcConfig> RomanceLlmByToken => _romanceLlmByToken;

	public IReadOnlyDictionary<string, NpcActivityContextConfig> ActivityContextByToken => _activityContextByToken;

	public IReadOnlyList<ValidationIssue> BuildFromPacks(IReadOnlyList<LoadedNpcPack> packs)
	{
		_npcsByToken.Clear();
		_aliasToNpcToken.Clear();
		_locationLoreByToken.Clear();
		_romanceLlmByToken.Clear();
		_activityContextByToken.Clear();
		List<ValidationIssue> list = new List<ValidationIssue>();
		foreach (LoadedNpcPack pack in packs)
		{
			string key;
			foreach (KeyValuePair<string, FrameworkNpcRecord> item in pack.NpcsByToken)
			{
				item.Deconstruct(out key, out var value);
				string text = key;
				FrameworkNpcRecord frameworkNpcRecord = value;
				if (_npcsByToken.ContainsKey(text))
				{
					list.Add(new ValidationIssue
					{
						Severity = ValidationSeverity.Error,
						Code = "E_DUPLICATE_NPC_TOKEN",
						Message = "NPC token '" + text + "' is duplicated across packs. Keep unique NPC ids.",
						PackId = pack.PackId,
						NpcId = frameworkNpcRecord.NpcId,
						SourcePath = "content/npcs.json"
					});
					continue;
				}
				_npcsByToken[text] = frameworkNpcRecord;
				RegisterAlias(text, text);
				RegisterAlias(frameworkNpcRecord.DisplayName, text);
				RegisterAlias(frameworkNpcRecord.NpcId, text);
				foreach (string alias in frameworkNpcRecord.Aliases)
				{
					RegisterAlias(alias, text);
				}
			}
			string value2;
			foreach (KeyValuePair<string, string> item2 in pack.LocationLoreByToken)
			{
				item2.Deconstruct(out key, out value2);
				string key2 = key;
				string value3 = value2;
				if (!string.IsNullOrWhiteSpace(value3))
				{
					_locationLoreByToken[key2] = value3;
				}
			}
			foreach (KeyValuePair<string, LoveLanguageNpcConfig> item3 in pack.RomanceLlmByNpcToken)
			{
				item3.Deconstruct(out value2, out var value4);
				string text2 = value2;
				LoveLanguageNpcConfig loveLanguageNpcConfig = value4;
				if (loveLanguageNpcConfig != null)
				{
					if (!_npcsByToken.ContainsKey(text2))
					{
						list.Add(new ValidationIssue
						{
							Severity = ValidationSeverity.Warning,
							Code = "W_ROMANCE_NPC_UNKNOWN",
							Message = "Romance config references unknown npc token '" + text2 + "' and will be ignored.",
							PackId = pack.PackId,
							NpcId = text2,
							SourcePath = "content/romance-llm.json"
						});
					}
					else
					{
						_romanceLlmByToken[text2] = loveLanguageNpcConfig;
					}
				}
			}
			foreach (KeyValuePair<string, NpcActivityContextConfig> item4 in pack.ActivityContextByNpcToken)
			{
				item4.Deconstruct(out value2, out var value5);
				string text3 = value2;
				NpcActivityContextConfig npcActivityContextConfig = value5;
				if (npcActivityContextConfig != null)
				{
					if (!_npcsByToken.ContainsKey(text3))
					{
						list.Add(new ValidationIssue
						{
							Severity = ValidationSeverity.Warning,
							Code = "W_ACTIVITY_NPC_UNKNOWN",
							Message = "Activity context references unknown npc token '" + text3 + "' and will be ignored.",
							PackId = pack.PackId,
							NpcId = text3,
							SourcePath = "content/activity-context.json"
						});
					}
					else
					{
						_activityContextByToken[text3] = npcActivityContextConfig;
					}
				}
			}
		}
		foreach (FrameworkNpcRecord value6 in _npcsByToken.Values)
		{
			foreach (string tiesToNpc in value6.Lore.TiesToNpcs)
			{
				string text4 = TextTokenUtility.NormalizeToken(tiesToNpc);
				if (!string.IsNullOrWhiteSpace(text4) && _npcsByToken.ContainsKey(text4))
				{
				}
			}
		}
		return list;
	}

	public IReadOnlyList<string> GetAllNpcDisplayNames()
	{
		return _npcsByToken.Values.Select((FrameworkNpcRecord v) => v.DisplayName).OrderBy((string n) => n, StringComparer.OrdinalIgnoreCase).ToArray();
	}

	public bool TryGetNpcByName(string? rawName, out FrameworkNpcRecord npc)
	{
		npc = null;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return false;
		}
		string text = TextTokenUtility.NormalizeToken(rawName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (_npcsByToken.TryGetValue(text, out FrameworkNpcRecord value))
		{
			npc = value;
			return true;
		}
		if (_aliasToNpcToken.TryGetValue(text, out string value2) && _npcsByToken.TryGetValue(value2, out FrameworkNpcRecord value3))
		{
			npc = value3;
			return true;
		}
		return false;
	}

	public bool TryGetLoveLanguageConfig(string? rawName, out LoveLanguageNpcConfig config)
	{
		config = null;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return false;
		}
		string text = TextTokenUtility.NormalizeToken(rawName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (_romanceLlmByToken.TryGetValue(text, out LoveLanguageNpcConfig value))
		{
			config = value;
			return true;
		}
		if (_aliasToNpcToken.TryGetValue(text, out string value2) && _romanceLlmByToken.TryGetValue(value2, out LoveLanguageNpcConfig value3))
		{
			config = value3;
			return true;
		}
		return false;
	}

	public bool TryGetActivityContextConfig(string? rawName, out NpcActivityContextConfig config)
	{
		config = null;
		if (string.IsNullOrWhiteSpace(rawName))
		{
			return false;
		}
		string text = TextTokenUtility.NormalizeToken(rawName);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (_activityContextByToken.TryGetValue(text, out NpcActivityContextConfig value))
		{
			config = value;
			return true;
		}
		if (_aliasToNpcToken.TryGetValue(text, out string value2) && _activityContextByToken.TryGetValue(value2, out NpcActivityContextConfig value3))
		{
			config = value3;
			return true;
		}
		return false;
	}

	public bool TryResolveNpcTokenInText(string? text, out string npcToken)
	{
		npcToken = string.Empty;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		foreach (string item in _aliasToNpcToken.Keys.OrderByDescending((string k) => k.Length))
		{
			if (!TextTokenUtility.ContainsToken(text, item) || !_aliasToNpcToken.TryGetValue(item, out string value) || !_npcsByToken.ContainsKey(value))
			{
				continue;
			}
			npcToken = value;
			return true;
		}
		return false;
	}

	public bool TryResolveNpcTokenFromTownEvent(object ev, out string npcToken)
	{
		npcToken = string.Empty;
		if (ev == null)
		{
			return false;
		}
		IEnumerable<string> enumerable = ReadStringEnumerableProperty(ev, "Tags");
		foreach (string item in enumerable)
		{
			if (TryResolveNpcTokenInText(item, out npcToken))
			{
				return true;
			}
		}
		string text = ReadStringProperty(ev, "Summary");
		string text2 = ReadStringProperty(ev, "Location");
		string text3 = text + " " + text2;
		if (TryResolveNpcTokenInText(text3, out npcToken))
		{
			return true;
		}
		return false;
	}

	public string BuildLorePromptBlock(string? npcName, string? locationName, string contextTag)
	{
		List<string> list = new List<string>();
		bool flag = TryGetNpcByName(npcName, out FrameworkNpcRecord npc);
		string locationLore = GetLocationLore(locationName);
		if (!flag && string.IsNullOrWhiteSpace(locationLore))
		{
			return string.Empty;
		}
		list.Add("CUSTOM_ROLEPLAY_RULE: Follow CUSTOM_NPC_LORE and CUSTOM_LOCATION_LORE exactly when provided.");
		list.Add("CUSTOM_CONTEXT: " + TextTokenUtility.TrimForPrompt(contextTag, 32) + ".");
		if (flag)
		{
			string value = ((npc.Lore.TiesToNpcs.Count == 0) ? "none" : string.Join(", ", npc.Lore.TiesToNpcs.Take(5)));
			string value2 = ((npc.Lore.TimelineAnchors.Count == 0) ? "none" : string.Join(", ", npc.Lore.TimelineAnchors.Take(4)));
			list.Add($"CUSTOM_NPC_LORE[{npc.DisplayName}]: role={TextTokenUtility.TrimForPrompt(npc.Lore.Role, 140)}; persona={TextTokenUtility.TrimForPrompt(npc.Lore.Persona, 140)}; speech={TextTokenUtility.TrimForPrompt(npc.Lore.Speech, 140)}; ties={TextTokenUtility.TrimForPrompt(npc.Lore.Ties, 160)}; boundaries={TextTokenUtility.TrimForPrompt(npc.Lore.Boundaries, 160)}; timeline={TextTokenUtility.TrimForPrompt(value2, 90)}; ties_to_npcs={TextTokenUtility.TrimForPrompt(value, 90)}.");
		}
		if (!string.IsNullOrWhiteSpace(locationLore))
		{
			list.Add("CUSTOM_LOCATION_LORE: " + TextTokenUtility.TrimForPrompt(locationLore, 220) + ".");
		}
		return string.Join(" ", list);
	}

	public string BuildReferencedNpcLorePromptBlock(string? playerText, string? speakingNpcName = null, int maxMatches = 2)
	{
		if (string.IsNullOrWhiteSpace(playerText) || _npcsByToken.Count == 0)
		{
			return string.Empty;
		}
		List<FrameworkNpcRecord> list = FindReferencedNpcRecords(playerText, speakingNpcName, maxMatches);
		if (list.Count == 0)
		{
			return string.Empty;
		}
		List<string> list2 = new List<string> { "CUSTOM_NPC_REFERENCE_RULE: If the player asks about a referenced custom NPC, use CUSTOM_NPC_REFERENCE_LORE and avoid inventing details.", "CUSTOM_NPC_RELATIONSHIP_RULE: Do not infer romance from two custom NPCs merely being seen together; honor explicit family, household, work, and friendship ties first." };
		foreach (FrameworkNpcRecord item in list)
		{
			list2.Add($"CUSTOM_NPC_REFERENCE_LORE[{item.DisplayName}]: role={TextTokenUtility.TrimForPrompt(item.Lore.Role, 120)}; persona={TextTokenUtility.TrimForPrompt(item.Lore.Persona, 120)}; speech={TextTokenUtility.TrimForPrompt(item.Lore.Speech, 110)}; ties={TextTokenUtility.TrimForPrompt(item.Lore.Ties, 130)}; boundaries={TextTokenUtility.TrimForPrompt(item.Lore.Boundaries, 130)}.");
		}
		return string.Join(" ", list2);
	}

	public string BuildLoreDebugDump(FrameworkNpcRecord npc)
	{
		string value = $"quest={npc.Modules.EnableQuestProposals}, rumors={npc.Modules.EnableRumors}, articles={npc.Modules.EnableArticles}, events={npc.Modules.EnableTownEvents}";
		return $"NPC[{npc.DisplayName}] token={npc.NpcToken} pack={npc.PackId} home={npc.HomeRegionToken} modules={value} role={npc.Lore.Role} persona={npc.Lore.Persona}";
	}

	private static string ReadStringProperty(object obj, string propertyName)
	{
		return (obj.GetType().GetProperty(propertyName)?.GetValue(obj) as string) ?? string.Empty;
	}

	private static IEnumerable<string> ReadStringEnumerableProperty(object obj, string propertyName)
	{
		object raw = obj.GetType().GetProperty(propertyName)?.GetValue(obj);
		if (raw == null)
		{
			yield break;
		}
		IEnumerable<string> typed = raw as IEnumerable<string>;
		if (typed != null)
		{
			foreach (string item in typed)
			{
				if (!string.IsNullOrWhiteSpace(item))
				{
					yield return item;
				}
			}
		}
		else
		{
			if (!(raw is IEnumerable untyped))
			{
				yield break;
			}
			foreach (object item2 in untyped)
			{
				string str = item2 as string;
				if (str != null && !string.IsNullOrWhiteSpace(str))
				{
					yield return str;
				}
			}
		}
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

	private void RegisterAlias(string rawAlias, string npcToken)
	{
		string text = TextTokenUtility.NormalizeToken(rawAlias);
		if (!string.IsNullOrWhiteSpace(text))
		{
			_aliasToNpcToken[text] = npcToken;
		}
	}

	private List<FrameworkNpcRecord> FindReferencedNpcRecords(string text, string? speakingNpcName, int maxMatches)
	{
		List<FrameworkNpcRecord> list = new List<FrameworkNpcRecord>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string text2 = TextTokenUtility.NormalizeToken(speakingNpcName);
		foreach (string item in _aliasToNpcToken.Keys.OrderByDescending((string k) => k.Length))
		{
			if (TextTokenUtility.ContainsToken(text, item) && _aliasToNpcToken.TryGetValue(item, out string value) && !string.IsNullOrWhiteSpace(value) && hashSet.Add(value) && (string.IsNullOrWhiteSpace(text2) || !text2.Equals(value, StringComparison.OrdinalIgnoreCase)) && _npcsByToken.TryGetValue(value, out FrameworkNpcRecord value2))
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
}
