using System;
using System.Collections.Generic;
using System.Linq;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;

namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianFlavorService
{
	private const int MaxGeneratedAsideCharacters = 50;

	private const int MaxStandaloneBubbleCharacters = 50;

	private const int MaxGeneratedAsideWords = 8;

	private const int SessionCacheCapacity = 20;

	private static readonly TimeSpan RejectionCooldown = TimeSpan.FromSeconds(90.0);

	private static readonly string[] PoeticTokens = new string[14]
	{
		"destiny", "fate", "echo", "echoes", "veil", "whisper", "whispers", "starlight", "moonlit", "prophecy",
		"omen", "omens", "cosmic", "ethereal"
	};

	private static readonly HashSet<string> OpeningStopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"a", "an", "and", "between", "for", "from", "guess", "hidden", "is", "it",
		"little", "look", "name", "number", "of", "one", "or", "pick", "prompt", "question",
		"riddle", "say", "the", "think", "this", "to", "today", "try", "word"
	};

	private static readonly Dictionary<string, string> NumberWordMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["zero"] = "0",
		["one"] = "1",
		["two"] = "2",
		["three"] = "3",
		["four"] = "4",
		["five"] = "5",
		["six"] = "6",
		["seven"] = "7",
		["eight"] = "8",
		["nine"] = "9",
		["ten"] = "10",
		["eleven"] = "11",
		["twelve"] = "12",
		["thirteen"] = "13",
		["fourteen"] = "14",
		["fifteen"] = "15",
		["sixteen"] = "16",
		["seventeen"] = "17",
		["eighteen"] = "18",
		["nineteen"] = "19",
		["twenty"] = "20"
	};

	private readonly IMonitor _monitor;

	private readonly object _gate = new object();

	private readonly Dictionary<string, string> _dailyIntroCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, string> _sessionCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private readonly LinkedList<string> _sessionOrder = new LinkedList<string>();

	private readonly Dictionary<string, LinkedListNode<string>> _sessionOrderNodes = new Dictionary<string, LinkedListNode<string>>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> _inflightKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, DateTime> _rejectionCooldownUntilUtc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

	private int _activeDay = -1;

	public TownSquareMagicianFlavorService(IMonitor monitor)
	{
		_monitor = monitor;
	}

	public void ResetForDay(int day)
	{
		day = Math.Max(1, day);
		lock (_gate)
		{
			if (_activeDay != day)
			{
				_activeDay = day;
				_dailyIntroCache.Clear();
				_sessionCache.Clear();
				_sessionOrder.Clear();
				_sessionOrderNodes.Clear();
				_inflightKeys.Clear();
				_rejectionCooldownUntilUtc.Clear();
			}
		}
	}

	public TownSquareMagicianFlavorRequest BuildOpeningRequest(SaveState state, TownSquareMagicianRoundView round)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		bool flag = IsBonusRound(townSquareMagician, round.RoundId);
		return BuildRequest(state, townSquareMagician, flag ? "practice_intro" : "daily_intro", round.Prompt, round.RoundId, round.Mode, round.RewardClaimedToday, flag, sessionEnded: false, solved: false);
	}

	public TownSquareMagicianFlavorRequest BuildFeedbackRequest(SaveState state, TownSquareMagicianGuessResult result, string submittedText)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		TownSquareMagicianRoundView currentRound = result.CurrentRound;
		string submittedText2 = (submittedText ?? string.Empty).Trim();
		string intent = ResolveFeedbackIntent(result, submittedText2);
		string roundId = currentRound?.RoundId ?? townSquareMagician.RoundId;
		string roundMode = currentRound?.Mode ?? townSquareMagician.RoundMode;
		bool rewardClaimedToday = currentRound?.RewardClaimedToday ?? townSquareMagician.RewardClaimedToday;
		return BuildRequest(state, townSquareMagician, intent, result.Feedback, roundId, roundMode, rewardClaimedToday, IsBonusRound(townSquareMagician, roundId), result.SessionEnded, result.Solved);
	}

	public TownSquareMagicianFlavorRequest BuildIntentRequest(SaveState state, TownSquareMagicianRoundView round, string intent, string coreText)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		return BuildRequest(state, townSquareMagician, intent, coreText, round.RoundId, round.Mode, round.RewardClaimedToday, IsBonusRound(townSquareMagician, round.RoundId), sessionEnded: false, solved: false);
	}

	public string BuildFeedbackFlavorText(TownSquareMagicianFlavorRequest request)
	{
		if (!ShouldShowFeedbackFlavor(request))
		{
			return string.Empty;
		}
		if (TryGetCachedAside(request, out string aside))
		{
			if (TryNormalizeStandaloneBubbleText(aside, out string normalizedText))
			{
				return normalizedText;
			}
			Invalidate(request, "cached-feedback-flavor-overflow");
		}
		return string.Empty;
	}

	public string BuildOpeningIntroText(TownSquareMagicianFlavorRequest request)
	{
		string text = NormalizeCoreText(request.CoreText);
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		if (TryGetCachedAside(request, out string aside))
		{
			if (TryNormalizeStandaloneBubbleText(aside, out string normalizedText) && !IsOpeningIntroRedundant(normalizedText, text))
			{
				return normalizedText;
			}
			Invalidate(request, "opening-intro-invalid");
		}
		string text2 = BuildLocalAside(request);
		if (!TryNormalizeStandaloneBubbleText(text2, out string normalizedText2))
		{
			return string.Empty;
		}
		return IsOpeningIntroRedundant(normalizedText2, text) ? string.Empty : normalizedText2;
	}

	public bool TryReservePrefetch(TownSquareMagicianFlavorRequest request)
	{
		string text = BuildCacheKey(request);
		DateTime utcNow = DateTime.UtcNow;
		lock (_gate)
		{
			ClearExpiredCooldowns(utcNow);
			if (HasCachedAsideInternal(request, text))
			{
				return false;
			}
			if (_inflightKeys.Contains(text))
			{
				return false;
			}
			if (_rejectionCooldownUntilUtc.TryGetValue(text, out var value) && value > utcNow)
			{
				return false;
			}
			_inflightKeys.Add(text);
			return true;
		}
	}

	public void CompletePrefetch(TownSquareMagicianFlavorRequest request, string? rawAside)
	{
		string text = BuildCacheKey(request);
		string text2 = ValidateGeneratedAside(rawAside);
		lock (_gate)
		{
			_inflightKeys.Remove(text);
			string normalizedText;
			if (string.IsNullOrWhiteSpace(text2))
			{
				_rejectionCooldownUntilUtc[text] = DateTime.UtcNow.Add(RejectionCooldown);
				RemoveCachedAsideInternal(request, text);
			}
			else if (!TryNormalizeStandaloneBubbleText(text2, out normalizedText))
			{
				_rejectionCooldownUntilUtc[text] = DateTime.UtcNow.Add(RejectionCooldown);
				RemoveCachedAsideInternal(request, text);
			}
			else
			{
				StoreCachedAsideInternal(request, text, normalizedText);
				_rejectionCooldownUntilUtc.Remove(text);
			}
		}
	}

	public void Invalidate(TownSquareMagicianFlavorRequest request, string reason)
	{
		string key = BuildCacheKey(request);
		lock (_gate)
		{
			RemoveCachedAsideInternal(request, key);
			_rejectionCooldownUntilUtc[key] = DateTime.UtcNow.Add(RejectionCooldown);
		}
		_monitor.Log($"Magician flavor cache invalidated ({reason}) for intent '{request.Intent}'.", (LogLevel)0);
	}

	public void LogFlavorFallback(string reason, TownSquareMagicianFlavorRequest request)
	{
		_monitor.Log($"Magician flavor fallback ({reason}) for intent '{request.Intent}'.", (LogLevel)0);
	}

	private TownSquareMagicianFlavorRequest BuildRequest(SaveState state, TownSquareMagicianState progress, string intent, string coreText, string roundId, string roundMode, bool rewardClaimedToday, bool isBonusRound, bool sessionEnded, bool solved)
	{
		return new TownSquareMagicianFlavorRequest
		{
			Day = Math.Max(1, state.Calendar.Day),
			Intent = intent,
			CoreText = NormalizeCoreText(coreText),
			RoundId = (roundId ?? string.Empty),
			RoundMode = (roundMode ?? string.Empty),
			RewardClaimedToday = rewardClaimedToday,
			IsBonusRound = isBonusRound,
			SessionEnded = sessionEnded,
			Solved = solved,
			ArcStageId = progress.ArcStageId,
			PlayStyleTag = progress.LastPlayStyleTag,
			TheatricalMode = ResolveTheatricalMode(progress, isBonusRound),
			AttemptsUsed = progress.AttemptsUsed,
			HintsUsed = progress.HintsUsed,
			ConsecutiveWins = progress.ConsecutiveWins,
			ConsecutiveLosses = progress.ConsecutiveLosses,
			LatestHeadline = GetLatestHeadline(state),
			RecentTownEventSummary = GetRecentTownEventSummary(state)
		};
	}

	private bool TryGetCachedAside(TownSquareMagicianFlavorRequest request, out string aside)
	{
		aside = string.Empty;
		string key = BuildCacheKey(request);
		lock (_gate)
		{
			if (IsDailyIntroRequest(request))
			{
				return _dailyIntroCache.TryGetValue(key, out aside) && !string.IsNullOrWhiteSpace(aside);
			}
			if (!_sessionCache.TryGetValue(key, out aside))
			{
				return false;
			}
			TouchSessionKeyInternal(key);
			return !string.IsNullOrWhiteSpace(aside);
		}
	}

	private bool HasCachedAsideInternal(TownSquareMagicianFlavorRequest request, string key)
	{
		return IsDailyIntroRequest(request) ? _dailyIntroCache.ContainsKey(key) : _sessionCache.ContainsKey(key);
	}

	private void StoreCachedAsideInternal(TownSquareMagicianFlavorRequest request, string key, string aside)
	{
		if (IsDailyIntroRequest(request))
		{
			_dailyIntroCache[key] = aside;
			return;
		}
		_sessionCache[key] = aside;
		TouchSessionKeyInternal(key);
		while (_sessionCache.Count > 20 && _sessionOrder.First != null)
		{
			string value = _sessionOrder.First.Value;
			_sessionOrder.RemoveFirst();
			_sessionOrderNodes.Remove(value);
			_sessionCache.Remove(value);
		}
	}

	private void RemoveCachedAsideInternal(TownSquareMagicianFlavorRequest request, string key)
	{
		if (IsDailyIntroRequest(request))
		{
			_dailyIntroCache.Remove(key);
			return;
		}
		_sessionCache.Remove(key);
		if (_sessionOrderNodes.TryGetValue(key, out LinkedListNode<string> value))
		{
			_sessionOrder.Remove(value);
			_sessionOrderNodes.Remove(key);
		}
	}

	private void TouchSessionKeyInternal(string key)
	{
		if (_sessionOrderNodes.TryGetValue(key, out LinkedListNode<string> value))
		{
			_sessionOrder.Remove(value);
			_sessionOrder.AddLast(value);
		}
		else
		{
			LinkedListNode<string> value2 = _sessionOrder.AddLast(key);
			_sessionOrderNodes[key] = value2;
		}
	}

	private static void ClearExpiredCooldowns(Dictionary<string, DateTime> cooldowns, DateTime now)
	{
		List<string> list = (from pair in cooldowns
			where pair.Value <= now
			select pair.Key).ToList();
		foreach (string item in list)
		{
			cooldowns.Remove(item);
		}
	}

	private void ClearExpiredCooldowns(DateTime now)
	{
		ClearExpiredCooldowns(_rejectionCooldownUntilUtc, now);
	}

	private static string ResolveFeedbackIntent(TownSquareMagicianGuessResult result, string submittedText)
	{
		if (string.Equals(submittedText, "hint", StringComparison.OrdinalIgnoreCase))
		{
			return "hint_dressing";
		}
		if (result.Solved)
		{
			return result.RewardGranted ? "victory_sting" : "practice_flavor";
		}
		if (result.SessionEnded)
		{
			return "consolation_sting";
		}
		return "banter_layer";
	}

	private static bool IsBonusRound(TownSquareMagicianState progress, string? roundId)
	{
		return progress.RewardClaimedToday && !string.IsNullOrWhiteSpace(progress.FeaturedRoundId) && !string.IsNullOrWhiteSpace(roundId) && !string.Equals(progress.FeaturedRoundId, roundId, StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsDailyIntroRequest(TownSquareMagicianFlavorRequest request)
	{
		return string.Equals(request.Intent, "daily_intro", StringComparison.OrdinalIgnoreCase);
	}

	private static bool ShouldShowFeedbackFlavor(TownSquareMagicianFlavorRequest request)
	{
		string intent = request.Intent;
		if (1 == 0)
		{
		}
		bool result = intent switch
		{
			"victory_sting" => true, 
			"practice_flavor" => true, 
			"consolation_sting" => true, 
			_ => false, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string ResolveTheatricalMode(TownSquareMagicianState progress, bool isBonusRound)
	{
		if (isBonusRound)
		{
			return "practice";
		}
		if (progress.ConsecutiveWins >= 2)
		{
			return "confident";
		}
		if (progress.ConsecutiveLosses >= 2)
		{
			return "needling";
		}
		if (string.Equals(progress.LastPlayStyleTag, "careful", StringComparison.OrdinalIgnoreCase))
		{
			return "measured";
		}
		return "street";
	}

	private static string? GetLatestHeadline(SaveState state)
	{
		return (from issue in state.Newspaper.Issues
			orderby issue.Day descending
			select (issue.Headline ?? string.Empty).Trim()).FirstOrDefault((string headline) => !string.IsNullOrWhiteSpace(headline));
	}

	private static string? GetRecentTownEventSummary(SaveState state)
	{
		int currentDay = Math.Max(1, state.Calendar.Day);
		return (from ev in state.TownMemory.Events
			where ev != null && currentDay - ev.Day <= 3
			orderby ev.Severity descending, ev.Day descending
			select (ev.Summary ?? string.Empty).Trim()).FirstOrDefault((string summary) => !string.IsNullOrWhiteSpace(summary));
	}

	private static string NormalizeCoreText(string? rawText)
	{
		if (string.IsNullOrWhiteSpace(rawText))
		{
			return string.Empty;
		}
		string text = rawText.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
		while (text.Contains("  ", StringComparison.Ordinal))
		{
			text = text.Replace("  ", " ", StringComparison.Ordinal);
		}
		return text;
	}

	private static string? ValidateGeneratedAside(string? rawAside)
	{
		if (string.IsNullOrWhiteSpace(rawAside))
		{
			return null;
		}
		string text = rawAside.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim()
			.Trim('"')
			.Trim('\'')
			.Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		if (text.StartsWith("{", StringComparison.Ordinal) || text.StartsWith("[", StringComparison.Ordinal))
		{
			return null;
		}
		if (text.Contains("sender_message", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		if (text.StartsWith("<", StringComparison.Ordinal))
		{
			int num = text.IndexOf('>');
			if (num > 0 && num + 1 < text.Length)
			{
				string text2 = text;
				int num2 = num + 1;
				text = text2.Substring(num2, text2.Length - num2).Trim();
			}
		}
		if (text.StartsWith("aside:", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text;
			int num2 = "aside:".Length;
			text = text2.Substring(num2, text2.Length - num2).Trim();
		}
		while (text.Contains("  ", StringComparison.Ordinal))
		{
			text = text.Replace("  ", " ", StringComparison.Ordinal);
		}
		if (string.IsNullOrWhiteSpace(text) || text.Length > 50)
		{
			return null;
		}
		if (!text.Any(char.IsLetter))
		{
			return null;
		}
		if (text.Count((char ch) => (ch == '!' || ch == '.' || ch == '?') ? true : false) > 1)
		{
			return null;
		}
		if (text.Contains(':', StringComparison.Ordinal) || text.Contains(';', StringComparison.Ordinal))
		{
			return null;
		}
		string[] array = text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (array.Length == 0 || array.Length > 8)
		{
			return null;
		}
		if (array.Any((string word) => PoeticTokens.Contains(word.Trim('.', '!', '?', ',', '\'').ToLowerInvariant(), StringComparer.Ordinal)))
		{
			return null;
		}
		return text.TrimEnd('.', '!', '?').Trim();
	}

	private static bool TryNormalizeStandaloneBubbleText(string? text, out string normalizedText)
	{
		normalizedText = NormalizeCoreText(text);
		if (string.IsNullOrWhiteSpace(normalizedText))
		{
			return false;
		}
		if (normalizedText.Length > 50)
		{
			return false;
		}
		return true;
	}

	private static bool IsOpeningIntroRedundant(string? introText, string promptText)
	{
		HashSet<string> hashSet = TokenizeForOpeningComparison(introText);
		HashSet<string> hashSet2 = TokenizeForOpeningComparison(promptText);
		if (hashSet.Count == 0 || hashSet2.Count == 0)
		{
			return false;
		}
		if (hashSet.SetEquals(hashSet2))
		{
			return true;
		}
		return hashSet.IsSubsetOf(hashSet2) || hashSet2.IsSubsetOf(hashSet);
	}

	private static HashSet<string> TokenizeForOpeningComparison(string? rawText)
	{
		string text = NormalizeCoreText(rawText).ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		}
		char[] value = text.Select((char ch) => char.IsLetterOrDigit(ch) ? ch : ' ').ToArray();
		string text2 = new string(value);
		while (text2.Contains("  ", StringComparison.Ordinal))
		{
			text2 = text2.Replace("  ", " ", StringComparison.Ordinal);
		}
		return (from token in text2.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			select NumberWordMap.TryGetValue(token, out string value2) ? value2 : token into token
			where !OpeningStopWords.Contains(token)
			select token).ToHashSet(StringComparer.OrdinalIgnoreCase);
	}

	private static string BuildLocalAside(TownSquareMagicianFlavorRequest request)
	{
		string intent = request.Intent;
		if (1 == 0)
		{
		}
		string result = intent switch
		{
			"daily_intro" => BuildOpeningAside(request), 
			"practice_intro" => I18n.Get("magician.flavor.practice_intro", "No prize now. Just practice."), 
			"hint_dressing" => BuildHintAside(request), 
			"victory_sting" => BuildVictoryAside(request), 
			"practice_flavor" => I18n.Get("magician.flavor.practice_win", "Still a clean guess."), 
			"consolation_sting" => BuildLossAside(request), 
			_ => BuildBanterAside(request), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string BuildOpeningAside(TownSquareMagicianFlavorRequest request)
	{
		string arcStageId = request.ArcStageId;
		if (1 == 0)
		{
		}
		string result = arcStageId switch
		{
			"town_mirror" => I18n.Get("magician.flavor.open.town_mirror", "You know my act by now."), 
			"old_roads" => I18n.Get("magician.flavor.open.old_roads", "I have a fresh one today."), 
			"house_of_cards" => I18n.Get("magician.flavor.open.house_of_cards", "Keep your eyes on me."), 
			"keen_eye" => I18n.Get("magician.flavor.open.keen_eye", "You are getting sharper."), 
			_ => I18n.Get("magician.flavor.open.street_smoke", "Try your luck."), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string BuildHintAside(TownSquareMagicianFlavorRequest request)
	{
		if (string.Equals(request.PlayStyleTag, "careful", StringComparison.OrdinalIgnoreCase))
		{
			return I18n.Get("magician.flavor.hint.careful", "Good. Take this one slow.");
		}
		return I18n.Get("magician.flavor.hint.default", "Here is your hint.");
	}

	private static string BuildVictoryAside(TownSquareMagicianFlavorRequest request)
	{
		if (request.ConsecutiveWins >= 2)
		{
			return I18n.Get("magician.flavor.win.streak", "You are on a run.");
		}
		if (string.Equals(request.PlayStyleTag, "sharp", StringComparison.OrdinalIgnoreCase))
		{
			return I18n.Get("magician.flavor.win.sharp", "Quick work.");
		}
		return I18n.Get("magician.flavor.win.default", "That is it.");
	}

	private static string BuildLossAside(TownSquareMagicianFlavorRequest request)
	{
		if (request.ConsecutiveLosses >= 2)
		{
			return I18n.Get("magician.flavor.loss.streak", "Not your day yet.");
		}
		return I18n.Get("magician.flavor.loss.default", "Missed this one.");
	}

	private static string BuildBanterAside(TownSquareMagicianFlavorRequest request)
	{
		if (!string.IsNullOrWhiteSpace(request.LatestHeadline))
		{
			return I18n.Get("magician.flavor.banter.headline", "Town is buzzing.");
		}
		if (!string.IsNullOrWhiteSpace(request.RecentTownEventSummary))
		{
			return I18n.Get("magician.flavor.banter.rumor", "Plenty of gossip around.");
		}
		if (string.Equals(request.PlayStyleTag, "dogged", StringComparison.OrdinalIgnoreCase))
		{
			return I18n.Get("magician.flavor.banter.dogged", "You keep coming at it.");
		}
		return I18n.Get("magician.flavor.banter.default", "Give it another shot.");
	}

	private static string BuildCacheKey(TownSquareMagicianFlavorRequest request)
	{
		if (!IsDailyIntroRequest(request))
		{
			string value = ((request.IsBonusRound || request.RewardClaimedToday) ? "practice" : "reward");
			string value2 = NormalizeBucket(request.PlayStyleTag, "steady");
			string value3 = NormalizeBucket(request.ArcStageId, "street_smoke");
			return $"session:{request.RoundId}:{request.Intent}:{value}:{value2}:{value3}";
		}
		return $"intro:{request.Day}:{request.RoundId}";
	}

	private static string NormalizeBucket(string? value, string fallback)
	{
		string text = (value ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return fallback;
		}
		return text;
	}
}
