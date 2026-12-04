using System;
using System.Collections.Generic;
using System.Linq;
using Netcode;
using StardewLivingRPG.CustomNpcFramework.Models;
using StardewLivingRPG.State;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Network;

namespace StardewLivingRPG.Systems;

public sealed class LoveLanguageEngineService
{
	private const int MaxRecentSignals = 40;

	private const int MicroDateSignalWindowDays = 14;

	private const int MinMicroDatePositiveSignals = 2;

	private const int MinMicroDateTrust = 8;

	private const int MinMicroDateSafety = 8;

	private const int MicroDateKeptTrustBonus = 2;

	private const int MicroDateKeptSafetyBonus = 2;

	private readonly Func<string, LoveLanguageNpcConfig?> _configResolver;

	private readonly IMonitor? _monitor;

	private readonly int _maxFriendshipPointsPerChat;

	private readonly int _friendshipDailyCap;

	public LoveLanguageEngineService(Func<string, LoveLanguageNpcConfig?> configResolver, IMonitor? monitor = null, int maxFriendshipPointsPerChat = 20, int friendshipDailyCap = 40)
	{
		_configResolver = configResolver ?? throw new ArgumentNullException("configResolver");
		_monitor = monitor;
		_maxFriendshipPointsPerChat = Math.Max(1, maxFriendshipPointsPerChat);
		_friendshipDailyCap = Math.Max(_maxFriendshipPointsPerChat, friendshipDailyCap);
	}

	public LoveLanguageNpcConfig? TryGetConfig(string? npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return null;
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = _configResolver(npcName.Trim());
		if (loveLanguageNpcConfig == null)
		{
			return null;
		}
		if (!string.Equals(loveLanguageNpcConfig.Mechanic, "LoveLanguageEngine", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return loveLanguageNpcConfig;
	}

	public bool TryBuildPromptBlock(SaveState state, string? npcName, int day, out string block)
	{
		block = string.Empty;
		if (state == null || string.IsNullOrWhiteSpace(npcName))
		{
			return false;
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = TryGetConfig(npcName);
		if (loveLanguageNpcConfig == null)
		{
			return false;
		}
		string text = NormalizeToken(npcName);
		LoveLanguageProfile profile = GetOrCreateProfile(state, text, loveLanguageNpcConfig.ProfileAxes, day);
		List<string> list = NormalizeDistinct(loveLanguageNpcConfig.ProfileAxes);
		string value = ((list.Count == 0) ? "none" : string.Join(", ", list.Select((string axis) => $"{axis}:{GetAxisValue(profile, axis)}")));
		List<string> values = NormalizeDistinct(loveLanguageNpcConfig.LLMOutputContract.NextBeatAllowed);
		List<string> values2 = NormalizeDistinct(loveLanguageNpcConfig.LLMOutputContract.RequiredFields);
		List<string> values3 = NormalizeDistinct(loveLanguageNpcConfig.MicroDateWhitelist.ObjectiveTypes);
		List<string> values4 = NormalizeDistinct(loveLanguageNpcConfig.MicroDateWhitelist.RewardBundles);
		string value2 = "none";
		if (state.Romance.ActiveMicroDates.TryGetValue(text, out MicroDateState value3) && value3 != null && string.Equals(value3.Status, "active", StringComparison.OrdinalIgnoreCase))
		{
			value2 = $"active(type={TrimForPrompt(value3.ObjectiveType, 24)}, payload={TrimForPrompt(value3.ObjectivePayload, 90)}, reward={TrimForPrompt(value3.RewardBundle, 40)}, expiresDay={value3.ExpiresDay})";
		}
		block = string.Join(" ", $"ROMANCE_PROFILE[{text}]: axes=[{value}] trust={profile.Trust} safety={profile.Safety} nextBeat={profile.NextBeat}.", $"ROMANCE_WHITELIST[{text}]: objectiveTypes=[{string.Join(", ", values3)}] rewardBundles=[{string.Join(", ", values4)}] nextBeatAllowed=[{string.Join(", ", values)}] requiredFields=[{string.Join(", ", values2)}].", $"ROMANCE_MICRO_DATE[{text}]: {value2}.", $"ROMANCE_GATE[{text}]: propose_micro_date requires trust>={8}, safety>={8}, positiveSignals(last{14}d)>={2}, nextBeat!=conflict, and no active micro-date.", "ROMANCE_RULES: If ROMANCE_GATE is unmet, do not promise date plans, meet times, or meet locations. Decline or defer naturally in-character.", "ROMANCE_RULES: Emit at most one romance command in a reply. Use romance commands only when context is genuinely relational and avoid forced progression.", "ROMANCE_RULES: signal_deltas values and trust/safety deltas must stay within -5..+5. Emit no romance command when confidence < 0.55.");
		if (block.Length > 1200)
		{
			block = block.Substring(0, 1200);
		}
		return true;
	}

	public LoveLanguageApplyResult ApplyProfileUpdate(SaveState state, string npcName, string intentId, RomanceProfileUpdateCommand command)
	{
		if (state == null)
		{
			return LoveLanguageApplyResult.Rejected("state missing", "E_ROMANCE_STATE_MISSING");
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = TryGetConfig(npcName);
		if (loveLanguageNpcConfig == null)
		{
			return LoveLanguageApplyResult.Rejected("romance config missing for '" + npcName + "'", "E_ROMANCE_CONFIG_MISSING");
		}
		if (command.Confidence < 0f || command.Confidence > 1f)
		{
			return LoveLanguageApplyResult.Rejected("romance confidence out of range (0..1)", "E_ROMANCE_CONFIDENCE_RANGE");
		}
		HashSet<string> hashSet = new HashSet<string>(NormalizeDistinct(loveLanguageNpcConfig.ProfileAxes), StringComparer.OrdinalIgnoreCase);
		if (hashSet.Count == 0)
		{
			return LoveLanguageApplyResult.Rejected("romance profile axes are missing", "E_ROMANCE_AXES_EMPTY");
		}
		string text = NormalizeToken(npcName);
		LoveLanguageProfile orCreateProfile = GetOrCreateProfile(state, text, loveLanguageNpcConfig.ProfileAxes, state.Calendar.Day);
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, int> signalDelta in command.SignalDeltas)
		{
			string text2 = NormalizeToken(signalDelta.Key);
			if (!string.IsNullOrWhiteSpace(text2))
			{
				if (!hashSet.Contains(text2))
				{
					return LoveLanguageApplyResult.Rejected("unknown romance axis '" + text2 + "'", "E_ROMANCE_AXIS_INVALID");
				}
				int num = Math.Clamp(signalDelta.Value, -5, 5);
				if (num != 0)
				{
					orCreateProfile.Axes.TryGetValue(text2, out var value);
					orCreateProfile.Axes[text2] = Math.Clamp(value + num, 0, 100);
					dictionary[text2] = num;
					orCreateProfile.RecentSignals.Add(new RomanceSignalEntry
					{
						Day = state.Calendar.Day,
						Axis = text2,
						Delta = num,
						Confidence = Math.Clamp(command.Confidence, 0f, 1f),
						Evidence = TrimForPrompt(command.Evidence, 160)
					});
				}
			}
		}
		List<string> list = NormalizeDistinct(loveLanguageNpcConfig.LLMOutputContract.NextBeatAllowed);
		string text3 = NormalizeToken(command.NextBeat);
		if (!string.IsNullOrWhiteSpace(text3))
		{
			if (list.Count > 0 && !list.Contains(text3, StringComparer.OrdinalIgnoreCase))
			{
				return LoveLanguageApplyResult.Rejected("next_beat '" + text3 + "' is not allowed", "E_ROMANCE_NEXT_BEAT_INVALID");
			}
			orCreateProfile.NextBeat = text3;
		}
		orCreateProfile.Trust = Math.Clamp(orCreateProfile.Trust + Math.Clamp(command.TrustDelta, -5, 5), -100, 100);
		orCreateProfile.Safety = Math.Clamp(orCreateProfile.Safety + Math.Clamp(command.SafetyDelta, -5, 5), -100, 100);
		orCreateProfile.LastUpdatedDay = state.Calendar.Day;
		if (orCreateProfile.RecentSignals.Count > 40)
		{
			orCreateProfile.RecentSignals = orCreateProfile.RecentSignals.TakeLast(40).ToList();
		}
		int friendshipPointsApplied = ApplyVanillaFriendshipSync(state, text, intentId, command, dictionary);
		state.Facts.Facts[$"romance:profile:{state.Calendar.Day}:{text}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "romance_engine"
		};
		return LoveLanguageApplyResult.Success("romance_profile:" + text, friendshipPointsApplied, dictionary);
	}

	public LoveLanguageApplyResult ApplyMicroDateProposal(SaveState state, string npcName, string intentId, MicroDateProposalCommand command)
	{
		if (state == null)
		{
			return LoveLanguageApplyResult.Rejected("state missing", "E_ROMANCE_STATE_MISSING");
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = TryGetConfig(npcName);
		if (loveLanguageNpcConfig == null)
		{
			return LoveLanguageApplyResult.Rejected("romance config missing for '" + npcName + "'", "E_ROMANCE_CONFIG_MISSING");
		}
		MicroDateEligibilityResult microDateEligibilityResult = EvaluateMicroDateEligibility(state, npcName);
		if (!microDateEligibilityResult.Eligible)
		{
			return LoveLanguageApplyResult.Rejected(microDateEligibilityResult.Reason, microDateEligibilityResult.ReasonCode);
		}
		string text = NormalizeToken(command.ObjectiveType);
		string text2 = (command.RewardBundle ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return LoveLanguageApplyResult.Rejected("objective_type missing", "E_ROMANCE_MICRO_DATE_OBJECTIVE_INVALID");
		}
		if (string.IsNullOrWhiteSpace(text2))
		{
			return LoveLanguageApplyResult.Rejected("reward_bundle missing", "E_ROMANCE_MICRO_DATE_REWARD_INVALID");
		}
		HashSet<string> hashSet = new HashSet<string>(NormalizeDistinct(loveLanguageNpcConfig.MicroDateWhitelist.ObjectiveTypes), StringComparer.OrdinalIgnoreCase);
		if (hashSet.Count > 0 && !hashSet.Contains(text))
		{
			return LoveLanguageApplyResult.Rejected("objective_type '" + text + "' not in whitelist", "E_ROMANCE_MICRO_DATE_OBJECTIVE_INVALID");
		}
		HashSet<string> hashSet2 = new HashSet<string>(NormalizeDistinct(loveLanguageNpcConfig.MicroDateWhitelist.RewardBundles), StringComparer.OrdinalIgnoreCase);
		if (hashSet2.Count > 0 && !hashSet2.Contains(text2))
		{
			return LoveLanguageApplyResult.Rejected("reward_bundle '" + text2 + "' not in whitelist", "E_ROMANCE_MICRO_DATE_REWARD_INVALID");
		}
		string text3 = (command.ObjectivePayload ?? string.Empty).Trim();
		if (text3.Length < 4)
		{
			return LoveLanguageApplyResult.Rejected("objective_payload is too short", "E_ROMANCE_MICRO_DATE_PAYLOAD_INVALID");
		}
		int num = Math.Clamp(command.ExpiryDays, 1, 3);
		string text4 = NormalizeToken(npcName);
		state.Romance.ActiveMicroDates[text4] = new MicroDateState
		{
			ObjectiveType = text,
			ObjectivePayload = TrimForPrompt(text3, 160),
			RewardBundle = text2,
			IssuedDay = state.Calendar.Day,
			ExpiresDay = state.Calendar.Day + num,
			Status = "active"
		};
		state.Facts.Facts[$"romance:micro_date:{state.Calendar.Day}:{text4}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "romance_engine"
		};
		return LoveLanguageApplyResult.Success($"micro_date:{text4}:{state.Calendar.Day}", 0, new Dictionary<string, int>());
	}

	public bool CompleteMeetMicroDate(SaveState state, string npcName, string meetupId)
	{
		string text = NormalizeToken(npcName);
		if (state?.Romance?.ActiveMicroDates == null || !state.Romance.ActiveMicroDates.TryGetValue(text, out MicroDateState value) || value == null || !string.Equals(value.Status, "active", StringComparison.OrdinalIgnoreCase) || !string.Equals(value.ObjectiveType, "meet_time_location", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		value.Status = "completed";
		LoveLanguageNpcConfig loveLanguageNpcConfig = TryGetConfig(npcName);
		if (loveLanguageNpcConfig != null)
		{
			LoveLanguageProfile orCreateProfile = GetOrCreateProfile(state, text, loveLanguageNpcConfig.ProfileAxes, state.Calendar.Day);
			orCreateProfile.Trust = Math.Clamp(orCreateProfile.Trust + 2, -100, 100);
			orCreateProfile.Safety = Math.Clamp(orCreateProfile.Safety + 2, -100, 100);
			orCreateProfile.LastUpdatedDay = state.Calendar.Day;
		}
		if (Game1.player?.friendshipData != null && TryResolveFriendshipKey(text, out string friendshipKey))
		{
			ApplyBoundedFriendshipPoints(state, text, friendshipKey, "micro_date_kept_" + meetupId, _maxFriendshipPointsPerChat);
		}
		state.Facts.Facts[$"romance:micro_date_completed:{state.Calendar.Day}:{text}:{value.RewardBundle}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "romance_engine"
		};
		return true;
	}

	public MicroDateEligibilityResult EvaluateMicroDateEligibility(SaveState state, string npcName)
	{
		if (state == null)
		{
			return MicroDateEligibilityResult.Denied("E_ROMANCE_STATE_MISSING", "state missing");
		}
		LoveLanguageNpcConfig loveLanguageNpcConfig = TryGetConfig(npcName);
		if (loveLanguageNpcConfig == null)
		{
			return MicroDateEligibilityResult.Denied("E_ROMANCE_CONFIG_MISSING", "romance config missing for '" + npcName + "'");
		}
		string text = NormalizeToken(npcName);
		LoveLanguageProfile orCreateProfile = GetOrCreateProfile(state, text, loveLanguageNpcConfig.ProfileAxes, state.Calendar.Day);
		int recentWindowStart = Math.Max(1, state.Calendar.Day - 14 + 1);
		int num = Enumerable.Count(orCreateProfile.RecentSignals, (RomanceSignalEntry signal) => signal != null && signal.Delta > 0 && signal.Day >= recentWindowStart);
		bool flag = state.Romance.ActiveMicroDates.TryGetValue(text, out MicroDateState value) && value != null && string.Equals(value.Status, "active", StringComparison.OrdinalIgnoreCase) && value.ExpiresDay >= state.Calendar.Day;
		string text2 = NormalizeToken(orCreateProfile.NextBeat);
		if (flag)
		{
			return MicroDateEligibilityResult.Denied("E_ROMANCE_MICRO_DATE_ALREADY_ACTIVE", "an active micro-date already exists", orCreateProfile.Trust, orCreateProfile.Safety, num, text2, hasActiveMicroDate: true);
		}
		if (text2.Equals("conflict", StringComparison.OrdinalIgnoreCase))
		{
			return MicroDateEligibilityResult.Denied("E_ROMANCE_MICRO_DATE_BEAT_CONFLICT", "micro-date blocked while relationship beat is conflict", orCreateProfile.Trust, orCreateProfile.Safety, num, text2);
		}
		if (orCreateProfile.Trust < 8 || orCreateProfile.Safety < 8 || num < 2)
		{
			string reason = $"micro-date gate unmet: trust={orCreateProfile.Trust}/{8}, safety={orCreateProfile.Safety}/{8}, positiveSignals={num}/{2} (last {14} days)";
			return MicroDateEligibilityResult.Denied("E_ROMANCE_MICRO_DATE_RELATIONSHIP_LOW", reason, orCreateProfile.Trust, orCreateProfile.Safety, num, text2);
		}
		return MicroDateEligibilityResult.Allowed(orCreateProfile.Trust, orCreateProfile.Safety, num, text2, hasActiveMicroDate: false);
	}

	public int ExpireMicroDates(SaveState state, int currentDay)
	{
		if (state?.Romance?.ActiveMicroDates == null || state.Romance.ActiveMicroDates.Count == 0)
		{
			return 0;
		}
		List<string> list = new List<string>();
		foreach (var (item, microDateState2) in state.Romance.ActiveMicroDates)
		{
			if (microDateState2 != null && string.Equals(microDateState2.Status, "active", StringComparison.OrdinalIgnoreCase) && microDateState2.ExpiresDay < currentDay)
			{
				list.Add(item);
			}
		}
		foreach (string item2 in list)
		{
			state.Romance.ActiveMicroDates.Remove(item2);
			state.Facts.Facts[$"romance:micro_date_expired:{currentDay}:{item2}"] = new FactValue
			{
				Value = true,
				SetDay = currentDay,
				Source = "romance_engine"
			};
		}
		return list.Count;
	}

	private int ApplyVanillaFriendshipSync(SaveState state, string npcToken, string intentId, RomanceProfileUpdateCommand command, IReadOnlyDictionary<string, int> appliedAxisDeltas)
	{
		if (Game1.player?.friendshipData == null)
		{
			return 0;
		}
		if (!TryResolveFriendshipKey(npcToken, out string friendshipKey))
		{
			return 0;
		}
		int num = appliedAxisDeltas.Values.Sum();
		int num2 = Math.Clamp(command.TrustDelta, -5, 5) * 2;
		int rawPoints = (int)Math.Round((double)(num + num2) * 1.5, MidpointRounding.AwayFromZero);
		return ApplyBoundedFriendshipPoints(state, npcToken, friendshipKey, intentId, rawPoints);
	}

	private int ApplyBoundedFriendshipPoints(SaveState state, string npcToken, string friendshipKey, string intentId, int rawPoints)
	{
		int num = Math.Clamp(rawPoints, -_maxFriendshipPointsPerChat, _maxFriendshipPointsPerChat);
		if (num == 0)
		{
			return 0;
		}
		int day = state.Calendar.Day;
		int dailyRomanceFriendshipNet = GetDailyRomanceFriendshipNet(state, day, npcToken);
		int max = _friendshipDailyCap - dailyRomanceFriendshipNet;
		int min = -_friendshipDailyCap - dailyRomanceFriendshipNet;
		int num2 = Math.Clamp(num, min, max);
		if (num2 == 0)
		{
			return 0;
		}
		NPC characterFromName = Game1.getCharacterFromName(friendshipKey, true, false);
		if (characterFromName == null)
		{
			return 0;
		}
		try
		{
			Game1.player.changeFriendship(num2, characterFromName);
		}
		catch (Exception ex)
		{
			IMonitor? monitor = _monitor;
			if (monitor != null)
			{
				monitor.Log("LoveLanguageEngine friendship sync skipped for '" + friendshipKey + "': " + ex.Message, (LogLevel)0);
			}
			return 0;
		}
		state.Facts.Facts[$"romance:vanilla_sync:day:{day}:{npcToken}:pts:{num2}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = day,
			Source = "romance_engine"
		};
		return num2;
	}

	private static int GetDailyRomanceFriendshipNet(SaveState state, int day, string npcToken)
	{
		string text = $"romance:vanilla_sync:day:{day}:{npcToken}:pts:";
		int num = 0;
		foreach (string key in state.Facts.Facts.Keys)
		{
			if (key.StartsWith(text, StringComparison.OrdinalIgnoreCase))
			{
				string text2 = key;
				int length = text.Length;
				string text3 = text2.Substring(length, text2.Length - length);
				int num2 = text3.IndexOf(':');
				string s = ((num2 >= 0) ? text3.Substring(0, num2) : text3);
				if (int.TryParse(s, out var result))
				{
					num += result;
				}
			}
		}
		return num;
	}

	private static bool TryResolveFriendshipKey(string npcName, out string friendshipKey)
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		friendshipKey = string.Empty;
		if (Game1.player?.friendshipData == null || string.IsNullOrWhiteSpace(npcName))
		{
			return false;
		}
		if (((NetDictionary<string, Friendship, NetRef<Friendship>, SerializableDictionary<string, Friendship>, NetStringDictionary<Friendship, NetRef<Friendship>>>)(object)Game1.player.friendshipData).ContainsKey(npcName))
		{
			friendshipKey = npcName;
			return true;
		}
		Enumerator<string, Friendship, NetRef<Friendship>, SerializableDictionary<string, Friendship>, NetStringDictionary<Friendship, NetRef<Friendship>>> enumerator = ((NetDictionary<string, Friendship, NetRef<Friendship>, SerializableDictionary<string, Friendship>, NetStringDictionary<Friendship, NetRef<Friendship>>>)(object)Game1.player.friendshipData).Keys.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				string current = enumerator.Current;
				if (!current.Equals(npcName, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				friendshipKey = current;
				return true;
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return false;
	}

	private static LoveLanguageProfile GetOrCreateProfile(SaveState state, string npcToken, IReadOnlyList<string> configuredAxes, int currentDay)
	{
		if (!state.Romance.Profiles.TryGetValue(npcToken, out LoveLanguageProfile value) || value == null)
		{
			value = new LoveLanguageProfile();
			state.Romance.Profiles[npcToken] = value;
		}
		List<string> list = NormalizeDistinct(configuredAxes);
		foreach (string item in list)
		{
			if (!value.Axes.ContainsKey(item))
			{
				value.Axes[item] = 50;
			}
		}
		if (string.IsNullOrWhiteSpace(value.NextBeat))
		{
			value.NextBeat = "warmth";
		}
		if (value.LastUpdatedDay <= 0)
		{
			value.LastUpdatedDay = Math.Max(1, currentDay);
		}
		return value;
	}

	private static int GetAxisValue(LoveLanguageProfile profile, string axis)
	{
		if (profile.Axes.TryGetValue(axis, out var value))
		{
			return value;
		}
		return 50;
	}

	private static List<string> NormalizeDistinct(IEnumerable<string>? values)
	{
		List<string> list = new List<string>();
		if (values == null)
		{
			return list;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string value in values)
		{
			string text = NormalizeToken(value);
			if (!string.IsNullOrWhiteSpace(text) && hashSet.Add(text))
			{
				list.Add(text);
			}
		}
		return list;
	}

	private static string NormalizeToken(string? value)
	{
		string text = (value ?? string.Empty).Trim().ToLowerInvariant().Replace(" ", "_", StringComparison.Ordinal)
			.Replace("-", "_", StringComparison.Ordinal);
		while (text.Contains("__", StringComparison.Ordinal))
		{
			text = text.Replace("__", "_", StringComparison.Ordinal);
		}
		return text.Trim('_');
	}

	private static string TrimForPrompt(string? value, int maxLength)
	{
		string text = (value ?? string.Empty).Trim();
		if (text.Length <= maxLength)
		{
			return text;
		}
		return text.Substring(0, Math.Max(1, maxLength - 3)) + "...";
	}
}
