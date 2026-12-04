using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class TownSquareMagicianService
{
	public const string MagicianNpcName = "Morrow";

	public const int MaxBubbleTextLength = 50;

	private const int RarePityThreshold = 7;

	private const int GrandPityThreshold = 120;

	private const int GrandTrinketUnlockYear = 2;

	private const int BottomOfMinesLevel = 120;

	private static readonly string[] SupportedMagicianLocales = new string[10] { "es", "pt-br", "ja", "ko", "de", "ru", "fr", "zh-cn", "it", "tr" };

	private static readonly Regex AsciiWordPattern = new Regex("\\b[A-Za-z]{3,}\\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly HashSet<string> EnglishLeakSensitiveLocales = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ja", "ko", "ru", "zh-cn" };

	private readonly IMonitor _monitor;

	private readonly IModHelper _helper;

	private readonly List<TownSquareMagicianRoundDefinition> _rounds;

	private readonly List<TownSquareMagicianRewardDefinition> _rewardPool;

	private readonly Dictionary<string, Dictionary<string, TownSquareMagicianRoundLocaleEntry>> _roundLocaleOverlays = new Dictionary<string, Dictionary<string, TownSquareMagicianRoundLocaleEntry>>(StringComparer.OrdinalIgnoreCase);

	public TownSquareMagicianService(IModHelper helper, IMonitor monitor)
	{
		_helper = helper;
		_monitor = monitor;
		_rounds = LoadCatalog(helper);
		_rewardPool = LoadRewardPool(helper);
		string[] supportedMagicianLocales = SupportedMagicianLocales;
		foreach (string locale in supportedMagicianLocales)
		{
			ValidateLocaleOverlayCoverage(locale);
		}
	}

	public bool IsMagicianNpc(string? rawName)
	{
		return !string.IsNullOrWhiteSpace(rawName) && rawName.Trim().Equals("Morrow", StringComparison.OrdinalIgnoreCase);
	}

	public void SyncForToday(SaveState state)
	{
		EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
	}

	public TownSquareMagicianRoundView? PeekCurrentRound(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition2 = ResolveRoundForSession(state, townSquareMagicianRoundDefinition);
		return (townSquareMagicianRoundDefinition2 == null) ? null : BuildRoundView(state.MiniGames.TownSquareMagician, LocalizeRound(townSquareMagicianRoundDefinition2));
	}

	public TownSquareMagicianRoundView? PeekUpcomingRound(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition2 = ResolveRoundForSession(state, townSquareMagicianRoundDefinition);
		if (townSquareMagicianRoundDefinition2 == null)
		{
			return null;
		}
		TownSquareMagicianState progress = new TownSquareMagicianState
		{
			Day = townSquareMagician.Day,
			Season = townSquareMagician.Season,
			FeaturedRoundId = townSquareMagician.FeaturedRoundId,
			RoundId = townSquareMagicianRoundDefinition2.Id,
			RoundMode = townSquareMagicianRoundDefinition2.Mode,
			RewardClaimedToday = townSquareMagician.RewardClaimedToday,
			SolvedToday = townSquareMagician.SolvedToday,
			LastFeedback = townSquareMagician.LastFeedback,
			LastOutcome = "fresh"
		};
		return BuildRoundView(progress, LocalizeRound(townSquareMagicianRoundDefinition2));
	}

	public TownSquareMagicianRoundView? BeginRoundSession(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = PrepareRoundForSession(state);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		bool flag = IsBonusRound(townSquareMagician, townSquareMagicianRoundDefinition);
		if (townSquareMagician.SessionsStartedToday == 0)
		{
			AwardArcProgress(townSquareMagician, 1);
		}
		if (flag)
		{
			townSquareMagician.LifetimeBonusRoundsPlayed++;
			AwardArcProgress(townSquareMagician, 1);
		}
		townSquareMagician.SessionsStartedToday++;
		state.Telemetry.Daily.TownSquareMagicianSessions++;
		townSquareMagician.LastPlayStyleTag = ResolvePlayStyleTag(townSquareMagician, townSquareMagicianRoundDefinition, solved: false);
		return BuildRoundView(townSquareMagician, LocalizeRound(townSquareMagicianRoundDefinition));
	}

	public TownSquareMagicianGuessResult SubmitGuess(SaveState state, string? rawGuess)
	{
		TownSquareMagicianRoundDefinition activeRound = GetActiveRound(state);
		if (activeRound == null)
		{
			return new TownSquareMagicianGuessResult
			{
				Accepted = false,
				Feedback = ClampBubbleText(I18n.Get("magician.feedback.unavailable", "No riddle is ready today."))
			};
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		string rawGuess2 = (rawGuess ?? string.Empty).Trim();
		if (townSquareMagician.AttemptsUsed >= activeRound.MaxAttempts)
		{
			townSquareMagician.LastOutcome = "lost";
			townSquareMagician.LastFeedback = ClampBubbleText(I18n.Get("magician.feedback.session_locked", "That round is spent. Ask again if you want another go."));
			return BuildResult(townSquareMagician, activeRound, accepted: false, solved: false, rewardGranted: false, sessionEnded: true, null, townSquareMagician.LastFeedback);
		}
		if (IsHintCommand(rawGuess2))
		{
			return SubmitHintRequest(townSquareMagician, activeRound);
		}
		if (string.Equals(activeRound.Mode, "guess_number", StringComparison.OrdinalIgnoreCase))
		{
			return SubmitNumberGuess(state, townSquareMagician, activeRound, rawGuess);
		}
		return SubmitWordGuess(state, townSquareMagician, activeRound, rawGuess);
	}

	public void ResetTodayProgress(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition != null)
		{
			TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
			townSquareMagician.FeaturedRoundId = townSquareMagicianRoundDefinition.Id;
			townSquareMagician.RoundId = townSquareMagicianRoundDefinition.Id;
			townSquareMagician.RoundMode = townSquareMagicianRoundDefinition.Mode;
			townSquareMagician.AttemptsUsed = 0;
			townSquareMagician.HintsUsed = 0;
			townSquareMagician.SolvedToday = false;
			townSquareMagician.RewardClaimedToday = false;
			townSquareMagician.LastOutcome = "fresh";
			townSquareMagician.LastFeedback = string.Empty;
			townSquareMagician.SessionsStartedToday = 0;
			townSquareMagician.LastPlayStyleTag = "steady";
			townSquareMagician.PlayedRoundIdsToday.Clear();
		}
	}

	public string BuildDebugSummary(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition == null)
		{
			return "Magician | no round loaded";
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		return $"Magician | npc={"Morrow"}, featured={townSquareMagician.FeaturedRoundId}, active={townSquareMagicianRoundDefinition.Id}, mode={townSquareMagicianRoundDefinition.Mode}, attempts={townSquareMagician.AttemptsUsed}/{townSquareMagicianRoundDefinition.MaxAttempts}, solved={townSquareMagician.SolvedToday}, rewardClaimed={townSquareMagician.RewardClaimedToday}, rarePity={townSquareMagician.RareDryRewardDays}, grandPity={townSquareMagician.GrandDryRewardDays}, lastOutcome={townSquareMagician.LastOutcome}, arc={townSquareMagician.ArcStageId}, style={townSquareMagician.LastPlayStyleTag}";
	}

	private TownSquareMagicianGuessResult SubmitNumberGuess(SaveState state, TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round, string? rawGuess)
	{
		string text = (rawGuess ?? string.Empty).Trim();
		if (IsHintCommand(text))
		{
			return SubmitHintRequest(progress, round);
		}
		if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return BuildResult(progress, round, accepted: false, solved: false, rewardGranted: false, sessionEnded: false, null, ClampBubbleText(I18n.Get("magician.feedback.invalid_number", "Speak a whole number, not smoke.")));
		}
		if (result < round.MinNumber || result > round.MaxNumber)
		{
			return BuildResult(progress, round, accepted: false, solved: false, rewardGranted: false, sessionEnded: false, null, ClampBubbleText(I18n.Get("magician.feedback.out_of_range", $"Keep it between {round.MinNumber} and {round.MaxNumber}.", new
			{
				min = round.MinNumber,
				max = round.MaxNumber
			})));
		}
		progress.AttemptsUsed++;
		int num = (int.TryParse(round.Answer, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) ? result2 : round.MinNumber);
		if (result == num)
		{
			return ResolveWin(state, progress, round);
		}
		string clueForAttempt = GetClueForAttempt(round, progress.AttemptsUsed + progress.HintsUsed - 1);
		string key = ((result < num) ? "magician.feedback.number.higher" : "magician.feedback.number.lower");
		string fallback = ((result < num) ? "Higher." : "Lower.");
		if (progress.AttemptsUsed >= round.MaxAttempts)
		{
			string text2 = I18n.Get("magician.feedback.loss_number", $"The number was {num}. Come back if you want another crack at it.", new
			{
				answer = num
			});
			MarkRoundPlayed(progress, round.Id);
			RecordLoss(progress, round);
			progress.LastOutcome = "lost";
			progress.LastFeedback = text2;
			return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: true, null, text2);
		}
		string text3 = (string.IsNullOrWhiteSpace(clueForAttempt) ? I18n.Get(key, fallback) : I18n.Get("magician.feedback.number.with_clue", I18n.Get(key, fallback) + " " + clueForAttempt, new
		{
			direction = I18n.Get(key, fallback),
			clue = clueForAttempt
		}));
		progress.LastOutcome = "in_progress";
		progress.LastFeedback = text3;
		return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: false, null, text3);
	}

	private TownSquareMagicianGuessResult SubmitHintRequest(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		int num = progress.AttemptsUsed + progress.HintsUsed;
		if (round.Clues.Count == 0 || num >= round.Clues.Count)
		{
			string text = I18n.Get("magician.feedback.hint.none", "That is all the free smoke I can spare.");
			progress.LastOutcome = ((progress.AttemptsUsed > 0) ? "in_progress" : "fresh");
			progress.LastFeedback = text;
			return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: false, null, text);
		}
		string clueForAttempt = GetClueForAttempt(round, num);
		progress.HintsUsed++;
		progress.LifetimeHintsUsed++;
		AwardArcProgress(progress, 1);
		progress.LastOutcome = ((progress.AttemptsUsed > 0 || progress.HintsUsed > 0) ? "in_progress" : "fresh");
		progress.LastPlayStyleTag = ResolvePlayStyleTag(progress, round, solved: false);
		progress.LastFeedback = I18n.Get("magician.feedback.hint.clue", "Hint: " + clueForAttempt, new
		{
			clue = clueForAttempt
		});
		return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: false, null, progress.LastFeedback);
	}

	private TownSquareMagicianGuessResult SubmitWordGuess(SaveState state, TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round, string? rawGuess)
	{
		string guess = NormalizeWordGuess(rawGuess);
		if (string.IsNullOrWhiteSpace(guess))
		{
			return BuildResult(progress, round, accepted: false, solved: false, rewardGranted: false, sessionEnded: false, null, ClampBubbleText(I18n.Get("magician.feedback.invalid_word", "Give me a word, plain and clear.")));
		}
		progress.AttemptsUsed++;
		if (GetAcceptedAnswers(round).Any((string answer) => string.Equals(guess, NormalizeWordGuess(answer), StringComparison.Ordinal)))
		{
			return ResolveWin(state, progress, round);
		}
		if (progress.AttemptsUsed >= round.MaxAttempts)
		{
			string revealAnswer = GetRevealAnswer(round);
			string text = I18n.Get("magician.feedback.loss_word", "The word was " + revealAnswer + ". Ask again if you want another try.", new
			{
				answer = revealAnswer
			});
			MarkRoundPlayed(progress, round.Id);
			RecordLoss(progress, round);
			progress.LastOutcome = "lost";
			progress.LastFeedback = text;
			return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: true, null, text);
		}
		string clueForAttempt = GetClueForAttempt(round, progress.AttemptsUsed + progress.HintsUsed - 1);
		string text2 = (string.IsNullOrWhiteSpace(clueForAttempt) ? I18n.Get("magician.feedback.word.retry", "Not that one. Listen close and try again.") : I18n.Get("magician.feedback.word.clue", "Not quite. Clue: " + clueForAttempt, new
		{
			clue = clueForAttempt
		}));
		progress.LastOutcome = "in_progress";
		progress.LastFeedback = text2;
		return BuildResult(progress, round, accepted: true, solved: false, rewardGranted: false, sessionEnded: false, null, text2);
	}

	private TownSquareMagicianGuessResult ResolveWin(SaveState state, TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		TownSquareMagicianRewardGrant townSquareMagicianRewardGrant = ((!progress.RewardClaimedToday) ? ResolveRewardGrant(state, progress, round) : null);
		bool flag = townSquareMagicianRewardGrant != null;
		if (flag)
		{
			progress.RewardClaimedToday = true;
			progress.LifetimeRewardClaims++;
			state.Telemetry.Daily.TownSquareMagicianRewardClaims++;
			UpdateRewardPity(progress, townSquareMagicianRewardGrant);
		}
		MarkRoundPlayed(progress, round.Id);
		progress.SolvedToday = true;
		progress.LifetimeWins++;
		progress.ConsecutiveWins++;
		progress.ConsecutiveLosses = 0;
		progress.LastPlayStyleTag = ResolvePlayStyleTag(progress, round, solved: true);
		AwardArcProgress(progress, flag ? 3 : 2);
		progress.LastOutcome = "won";
		state.Telemetry.Daily.TownSquareMagicianWins++;
		string text = BuildRewardWinText(townSquareMagicianRewardGrant);
		string text2 = BuildRewardWinSuffix(townSquareMagicianRewardGrant);
		string text3 = (string.IsNullOrWhiteSpace(round.VictoryLine) ? text : (round.VictoryLine + " " + text2));
		string feedback = (progress.LastFeedback = ((!flag) ? I18n.Get("magician.feedback.win_no_reward", "Prize is claimed, but you still got it.") : ((text3.Length <= 50) ? text3 : text)));
		return BuildResult(progress, round, accepted: true, solved: true, flag, sessionEnded: true, townSquareMagicianRewardGrant, feedback);
	}

	private TownSquareMagicianGuessResult BuildResult(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round, bool accepted, bool solved, bool rewardGranted, bool sessionEnded, TownSquareMagicianRewardGrant? rewardGrant, string feedback)
	{
		return new TownSquareMagicianGuessResult
		{
			Accepted = accepted,
			Solved = solved,
			RewardGranted = rewardGranted,
			SessionEnded = sessionEnded,
			RewardGrant = rewardGrant,
			Feedback = ClampBubbleText(feedback),
			CurrentRound = BuildRoundView(progress, round)
		};
	}

	private TownSquareMagicianRoundView BuildRoundView(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		return new TownSquareMagicianRoundView
		{
			RoundId = round.Id,
			Mode = round.Mode,
			ModeLabel = (string.Equals(round.Mode, "guess_number", StringComparison.OrdinalIgnoreCase) ? I18n.Get("magician.mode.number", "Guess the Number") : I18n.Get("magician.mode.word", "Guess the Word")),
			Prompt = BuildPromptText(round),
			OpeningLine = ClampBubbleText(round.OpeningLine),
			RewardLabel = ((_rewardPool.Count > 0) ? I18n.Get("magician.reward.item", "A small trinket") : I18n.Get("magician.reward.gold", $"+{round.RewardGold}g", new
			{
				reward = round.RewardGold
			})),
			AttemptsUsed = progress.AttemptsUsed,
			AttemptsRemaining = Math.Max(0, round.MaxAttempts - progress.AttemptsUsed),
			MaxAttempts = round.MaxAttempts,
			RewardClaimedToday = progress.RewardClaimedToday,
			SolvedToday = progress.SolvedToday,
			LastFeedback = ClampBubbleText(progress.LastFeedback)
		};
	}

	private TownSquareMagicianRoundDefinition? EnsureRoundForToday(SaveState state, bool resetProgressIfRoundChanged)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		int num = Math.Max(1, state.Calendar.Day);
		string text = (state.Calendar.Season ?? string.Empty).Trim().ToLowerInvariant();
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = ResolveRoundForToday(state);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		if ((townSquareMagician.Day == num && string.Equals(townSquareMagician.Season, text, StringComparison.OrdinalIgnoreCase) && string.Equals(townSquareMagician.FeaturedRoundId, townSquareMagicianRoundDefinition.Id, StringComparison.OrdinalIgnoreCase)) || !resetProgressIfRoundChanged)
		{
			return townSquareMagicianRoundDefinition;
		}
		townSquareMagician.Day = num;
		townSquareMagician.Season = text;
		townSquareMagician.FeaturedRoundId = townSquareMagicianRoundDefinition.Id;
		townSquareMagician.RoundId = townSquareMagicianRoundDefinition.Id;
		townSquareMagician.RoundMode = townSquareMagicianRoundDefinition.Mode;
		townSquareMagician.AttemptsUsed = 0;
		townSquareMagician.HintsUsed = 0;
		townSquareMagician.SolvedToday = false;
		townSquareMagician.RewardClaimedToday = false;
		townSquareMagician.LastOutcome = "fresh";
		townSquareMagician.LastFeedback = string.Empty;
		townSquareMagician.SessionsStartedToday = 0;
		townSquareMagician.LastPlayStyleTag = "steady";
		townSquareMagician.PlayedRoundIdsToday.Clear();
		return townSquareMagicianRoundDefinition;
	}

	private TownSquareMagicianRoundDefinition? PrepareRoundForSession(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		bool flag = string.Equals(townSquareMagician.LastOutcome, "won", StringComparison.OrdinalIgnoreCase) || string.Equals(townSquareMagician.LastOutcome, "lost", StringComparison.OrdinalIgnoreCase);
		string roundId = townSquareMagician.RoundId;
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition2 = ResolveRoundForSession(state, townSquareMagicianRoundDefinition) ?? townSquareMagicianRoundDefinition;
		townSquareMagician.RoundId = townSquareMagicianRoundDefinition2.Id;
		townSquareMagician.RoundMode = townSquareMagicianRoundDefinition2.Mode;
		if (flag || !string.Equals(roundId, townSquareMagicianRoundDefinition2.Id, StringComparison.OrdinalIgnoreCase))
		{
			townSquareMagician.AttemptsUsed = 0;
			townSquareMagician.HintsUsed = 0;
			townSquareMagician.LastOutcome = "fresh";
			townSquareMagician.LastFeedback = string.Empty;
		}
		return townSquareMagicianRoundDefinition2;
	}

	private TownSquareMagicianRoundDefinition? GetActiveRound(SaveState state)
	{
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = EnsureRoundForToday(state, resetProgressIfRoundChanged: true);
		if (townSquareMagicianRoundDefinition == null)
		{
			return null;
		}
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		TownSquareMagicianRoundDefinition roundById = GetRoundById(townSquareMagician.RoundId);
		if (roundById != null)
		{
			return LocalizeRound(roundById);
		}
		townSquareMagician.RoundId = townSquareMagicianRoundDefinition.Id;
		townSquareMagician.RoundMode = townSquareMagicianRoundDefinition.Mode;
		return LocalizeRound(townSquareMagicianRoundDefinition);
	}

	private TownSquareMagicianRoundDefinition? GetRoundById(string? roundId)
	{
		if (string.IsNullOrWhiteSpace(roundId))
		{
			return null;
		}
		return _rounds.FirstOrDefault((TownSquareMagicianRoundDefinition round) => string.Equals(round.Id, roundId, StringComparison.OrdinalIgnoreCase));
	}

	private TownSquareMagicianRoundDefinition? ResolveRoundForSession(SaveState state, TownSquareMagicianRoundDefinition featuredRound)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		bool flag = string.Equals(townSquareMagician.LastOutcome, "won", StringComparison.OrdinalIgnoreCase) || string.Equals(townSquareMagician.LastOutcome, "lost", StringComparison.OrdinalIgnoreCase);
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = GetRoundById(townSquareMagician.RoundId) ?? featuredRound;
		if (flag)
		{
			return SelectNextUnplayedRound(state, featuredRound) ?? townSquareMagicianRoundDefinition;
		}
		if (string.IsNullOrWhiteSpace(townSquareMagician.RoundId))
		{
			return featuredRound;
		}
		return townSquareMagicianRoundDefinition;
	}

	private TownSquareMagicianRoundDefinition? SelectNextUnplayedRound(SaveState state, TownSquareMagicianRoundDefinition featuredRound)
	{
		TownSquareMagicianState townSquareMagician = state.MiniGames.TownSquareMagician;
		HashSet<string> usedIds = new HashSet<string>(townSquareMagician.PlayedRoundIdsToday.Where((string id) => !string.IsNullOrWhiteSpace(id)), StringComparer.OrdinalIgnoreCase);
		List<TownSquareMagicianRoundDefinition> orderedRoundsForDay = GetOrderedRoundsForDay(state);
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = orderedRoundsForDay.FirstOrDefault((TownSquareMagicianRoundDefinition round) => !usedIds.Contains(round.Id));
		if (townSquareMagicianRoundDefinition != null)
		{
			return townSquareMagicianRoundDefinition;
		}
		TownSquareMagicianRoundDefinition roundById = GetRoundById(townSquareMagician.RoundId);
		return roundById ?? featuredRound;
	}

	private static void MarkRoundPlayed(TownSquareMagicianState progress, string roundId)
	{
		if (!string.IsNullOrWhiteSpace(roundId) && !progress.PlayedRoundIdsToday.Any((string existing) => string.Equals(existing, roundId, StringComparison.OrdinalIgnoreCase)))
		{
			progress.PlayedRoundIdsToday.Add(roundId);
		}
	}

	private static bool IsBonusRound(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		return progress.RewardClaimedToday && !string.IsNullOrWhiteSpace(progress.FeaturedRoundId) && !string.Equals(progress.FeaturedRoundId, round.Id, StringComparison.OrdinalIgnoreCase);
	}

	private static void RecordLoss(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		progress.LifetimeLosses++;
		progress.ConsecutiveLosses++;
		progress.ConsecutiveWins = 0;
		progress.LastPlayStyleTag = ResolvePlayStyleTag(progress, round, solved: false);
		AwardArcProgress(progress, 1);
	}

	private static string ResolvePlayStyleTag(TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round, bool solved)
	{
		if (progress.HintsUsed >= 2)
		{
			return "careful";
		}
		if (solved && progress.AttemptsUsed <= 1)
		{
			return "sharp";
		}
		if (progress.AttemptsUsed >= Math.Max(1, round.MaxAttempts - 1))
		{
			return "dogged";
		}
		if (IsBonusRound(progress, round))
		{
			return "restless";
		}
		return "steady";
	}

	private static void AwardArcProgress(TownSquareMagicianState progress, int amount)
	{
		if (amount > 0)
		{
			progress.ArcProgressPoints += amount;
			progress.ArcStageId = ResolveArcStageId(progress.ArcProgressPoints);
		}
	}

	private static string ResolveArcStageId(int points)
	{
		if (points >= 24)
		{
			return "town_mirror";
		}
		if (points >= 16)
		{
			return "old_roads";
		}
		if (points >= 9)
		{
			return "house_of_cards";
		}
		if (points >= 4)
		{
			return "keen_eye";
		}
		return "street_smoke";
	}

	private static int ComputeStableRoundWeight(string dayKey, string roundId)
	{
		int num = 17;
		string text = dayKey + ":" + roundId;
		foreach (char c in text)
		{
			num = num * 31 + c;
		}
		return num;
	}

	private TownSquareMagicianRoundDefinition? ResolveRoundForToday(SaveState state)
	{
		if (_rounds.Count == 0)
		{
			return null;
		}
		return GetOrderedRoundsForDay(state).FirstOrDefault();
	}

	private static string GetClueForAttempt(TownSquareMagicianRoundDefinition round, int clueIndex)
	{
		if (round.Clues.Count == 0 || clueIndex < 0 || clueIndex >= round.Clues.Count)
		{
			return string.Empty;
		}
		return ClampBubbleText((round.Clues[clueIndex] ?? string.Empty).Trim());
	}

	private static string BuildPromptText(TownSquareMagicianRoundDefinition round)
	{
		if (string.Equals(round.Mode, "guess_number", StringComparison.OrdinalIgnoreCase))
		{
			if (!string.IsNullOrWhiteSpace(round.Prompt) && !string.Equals(round.Prompt, "Guess the number.", StringComparison.OrdinalIgnoreCase))
			{
				return ClampBubbleText(round.Prompt);
			}
			return ClampBubbleText(I18n.Get("magician.prompt.number", $"Guess a number from {round.MinNumber} to {round.MaxNumber}.", new
			{
				min = round.MinNumber,
				max = round.MaxNumber
			}));
		}
		if (!string.IsNullOrWhiteSpace(round.Prompt) && !string.Equals(round.Prompt, "Guess the hidden word.", StringComparison.OrdinalIgnoreCase) && !string.Equals(round.Prompt, "Name the hidden word.", StringComparison.OrdinalIgnoreCase))
		{
			return ClampBubbleText(round.Prompt);
		}
		return ClampBubbleText(I18n.Get("magician.prompt.word", "Guess the hidden word."));
	}

	public static string ClampBubbleText(string? rawText)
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
		if (text.Length <= 50)
		{
			return text;
		}
		return text.Substring(0, 47).TrimEnd() + "...";
	}

	private static string NormalizeWordGuess(string? rawGuess)
	{
		if (string.IsNullOrWhiteSpace(rawGuess))
		{
			return string.Empty;
		}
		string text = rawGuess.Trim().Normalize(NormalizationForm.FormD);
		char[] value = (from ch in text.Trim()
			where CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark
			select ch).Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray();
		return new string(value);
	}

	private bool IsHintCommand(string? rawGuess)
	{
		string text = NormalizeWordGuess(rawGuess);
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		IEnumerable<string> enumerable = (from alias in I18n.Get("magician.command.hint_aliases", "hint").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Append("hint")
				.Select(NormalizeWordGuess)
			where !string.IsNullOrWhiteSpace(alias)
			select alias).Distinct(StringComparer.Ordinal);
		foreach (string item in enumerable)
		{
			if (string.Equals(text, item, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private IReadOnlyList<string> GetAcceptedAnswers(TownSquareMagicianRoundDefinition round)
	{
		if (round.AcceptedAnswers.Count > 0)
		{
			return round.AcceptedAnswers;
		}
		return string.IsNullOrWhiteSpace(round.Answer) ? Array.Empty<string>() : new string[1] { round.Answer };
	}

	private static string GetRevealAnswer(TownSquareMagicianRoundDefinition round)
	{
		if (!string.IsNullOrWhiteSpace(round.RevealAnswer))
		{
			return round.RevealAnswer;
		}
		if (round.AcceptedAnswers.Count > 0 && !string.IsNullOrWhiteSpace(round.AcceptedAnswers[0]))
		{
			return round.AcceptedAnswers[0];
		}
		return round.Answer;
	}

	private TownSquareMagicianRoundDefinition LocalizeRound(TownSquareMagicianRoundDefinition round)
	{
		TownSquareMagicianRoundLocaleEntry townSquareMagicianRoundLocaleEntry = ResolveLocaleOverlay(round.Id);
		if (townSquareMagicianRoundLocaleEntry == null)
		{
			return EnsureAcceptedAnswers(round);
		}
		TownSquareMagicianRoundDefinition townSquareMagicianRoundDefinition = new TownSquareMagicianRoundDefinition
		{
			Id = round.Id,
			Season = round.Season,
			Day = round.Day,
			Mode = round.Mode,
			Prompt = (string.IsNullOrWhiteSpace(townSquareMagicianRoundLocaleEntry.Prompt) ? round.Prompt : townSquareMagicianRoundLocaleEntry.Prompt.Trim()),
			Answer = round.Answer,
			MinNumber = round.MinNumber,
			MaxNumber = round.MaxNumber,
			MaxAttempts = round.MaxAttempts,
			RewardGold = round.RewardGold,
			OpeningLine = (string.IsNullOrWhiteSpace(townSquareMagicianRoundLocaleEntry.OpeningLine) ? round.OpeningLine : townSquareMagicianRoundLocaleEntry.OpeningLine.Trim()),
			VictoryLine = (string.IsNullOrWhiteSpace(townSquareMagicianRoundLocaleEntry.VictoryLine) ? round.VictoryLine : townSquareMagicianRoundLocaleEntry.VictoryLine.Trim()),
			Clues = ((townSquareMagicianRoundLocaleEntry.Clues.Count > 0) ? (from clue in townSquareMagicianRoundLocaleEntry.Clues
				where !string.IsNullOrWhiteSpace(clue)
				select clue.Trim()).ToList() : new List<string>(round.Clues)),
			RevealAnswer = (string.IsNullOrWhiteSpace(townSquareMagicianRoundLocaleEntry.RevealAnswer) ? round.RevealAnswer : townSquareMagicianRoundLocaleEntry.RevealAnswer.Trim())
		};
		if (townSquareMagicianRoundLocaleEntry.Answers.Count > 0)
		{
			townSquareMagicianRoundDefinition.AcceptedAnswers = (from answer in townSquareMagicianRoundLocaleEntry.Answers
				where !string.IsNullOrWhiteSpace(answer)
				select answer.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		}
		else if (round.AcceptedAnswers.Count > 0)
		{
			townSquareMagicianRoundDefinition.AcceptedAnswers = new List<string>(round.AcceptedAnswers);
		}
		else if (!string.IsNullOrWhiteSpace(round.Answer))
		{
			townSquareMagicianRoundDefinition.AcceptedAnswers = new List<string> { round.Answer };
		}
		if (string.IsNullOrWhiteSpace(townSquareMagicianRoundDefinition.RevealAnswer))
		{
			townSquareMagicianRoundDefinition.RevealAnswer = GetRevealAnswer(townSquareMagicianRoundDefinition);
		}
		return RepairLocalizedStructuralClues(round, townSquareMagicianRoundDefinition, NormalizeOverlayLocale(I18n.GetCurrentLocaleCode()));
	}

	private TownSquareMagicianRoundDefinition EnsureAcceptedAnswers(TownSquareMagicianRoundDefinition round)
	{
		if (round.AcceptedAnswers.Count > 0 || string.IsNullOrWhiteSpace(round.Answer))
		{
			return round;
		}
		return new TownSquareMagicianRoundDefinition
		{
			Id = round.Id,
			Season = round.Season,
			Day = round.Day,
			Mode = round.Mode,
			Prompt = round.Prompt,
			Answer = round.Answer,
			MinNumber = round.MinNumber,
			MaxNumber = round.MaxNumber,
			MaxAttempts = round.MaxAttempts,
			RewardGold = round.RewardGold,
			OpeningLine = round.OpeningLine,
			VictoryLine = round.VictoryLine,
			Clues = new List<string>(round.Clues),
			AcceptedAnswers = new List<string> { round.Answer },
			RevealAnswer = (string.IsNullOrWhiteSpace(round.RevealAnswer) ? round.Answer : round.RevealAnswer)
		};
	}

	private TownSquareMagicianRoundLocaleEntry? ResolveLocaleOverlay(string roundId)
	{
		if (string.IsNullOrWhiteSpace(roundId))
		{
			return null;
		}
		TownSquareMagicianRoundLocaleEntry townSquareMagicianRoundLocaleEntry = null;
		foreach (string item in BuildLocaleFallback(I18n.GetCurrentLocaleCode()).Reverse())
		{
			Dictionary<string, TownSquareMagicianRoundLocaleEntry> localeOverlayCatalog = GetLocaleOverlayCatalog(item);
			if (localeOverlayCatalog.Count != 0 && localeOverlayCatalog.TryGetValue(roundId, out var value))
			{
				townSquareMagicianRoundLocaleEntry = MergeLocaleOverlayEntry(townSquareMagicianRoundLocaleEntry, value);
			}
		}
		return townSquareMagicianRoundLocaleEntry;
	}

	private Dictionary<string, TownSquareMagicianRoundLocaleEntry> GetLocaleOverlayCatalog(string locale)
	{
		if (_roundLocaleOverlays.TryGetValue(locale, out Dictionary<string, TownSquareMagicianRoundLocaleEntry> value))
		{
			return value;
		}
		string text = "assets/town-square-magician-rounds." + locale + ".json";
		try
		{
			TownSquareMagicianRoundLocaleCatalog townSquareMagicianRoundLocaleCatalog = _helper.Data.ReadJsonFile<TownSquareMagicianRoundLocaleCatalog>(text);
			Dictionary<string, TownSquareMagicianRoundLocaleEntry> dictionary = ((townSquareMagicianRoundLocaleCatalog?.Rounds != null) ? new Dictionary<string, TownSquareMagicianRoundLocaleEntry>(townSquareMagicianRoundLocaleCatalog.Rounds, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, TownSquareMagicianRoundLocaleEntry>(StringComparer.OrdinalIgnoreCase));
			_roundLocaleOverlays[locale] = dictionary;
			return dictionary;
		}
		catch (Exception ex)
		{
			_monitor.Log("Failed to load magician locale overlay '" + text + "': " + ex.Message, (LogLevel)3);
			Dictionary<string, TownSquareMagicianRoundLocaleEntry> dictionary2 = new Dictionary<string, TownSquareMagicianRoundLocaleEntry>(StringComparer.OrdinalIgnoreCase);
			_roundLocaleOverlays[locale] = dictionary2;
			return dictionary2;
		}
	}

	private static TownSquareMagicianRoundLocaleEntry MergeLocaleOverlayEntry(TownSquareMagicianRoundLocaleEntry? original, TownSquareMagicianRoundLocaleEntry overlay)
	{
		TownSquareMagicianRoundLocaleEntry townSquareMagicianRoundLocaleEntry = new TownSquareMagicianRoundLocaleEntry();
		if (original != null)
		{
			townSquareMagicianRoundLocaleEntry.Prompt = original.Prompt;
			townSquareMagicianRoundLocaleEntry.OpeningLine = original.OpeningLine;
			townSquareMagicianRoundLocaleEntry.VictoryLine = original.VictoryLine;
			townSquareMagicianRoundLocaleEntry.RevealAnswer = original.RevealAnswer;
			townSquareMagicianRoundLocaleEntry.Clues = new List<string>(original.Clues);
			townSquareMagicianRoundLocaleEntry.Answers = new List<string>(original.Answers);
		}
		if (!string.IsNullOrWhiteSpace(overlay.Prompt))
		{
			townSquareMagicianRoundLocaleEntry.Prompt = overlay.Prompt.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.OpeningLine))
		{
			townSquareMagicianRoundLocaleEntry.OpeningLine = overlay.OpeningLine.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.VictoryLine))
		{
			townSquareMagicianRoundLocaleEntry.VictoryLine = overlay.VictoryLine.Trim();
		}
		if (!string.IsNullOrWhiteSpace(overlay.RevealAnswer))
		{
			townSquareMagicianRoundLocaleEntry.RevealAnswer = overlay.RevealAnswer.Trim();
		}
		if (overlay.Clues.Count > 0)
		{
			townSquareMagicianRoundLocaleEntry.Clues = (from clue in overlay.Clues
				where !string.IsNullOrWhiteSpace(clue)
				select clue.Trim()).ToList();
		}
		if (overlay.Answers.Count > 0)
		{
			townSquareMagicianRoundLocaleEntry.Answers = (from answer in overlay.Answers
				where !string.IsNullOrWhiteSpace(answer)
				select answer.Trim()).ToList();
		}
		return townSquareMagicianRoundLocaleEntry;
	}

	private IEnumerable<string> BuildLocaleFallback(string locale)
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

	private List<TownSquareMagicianRoundDefinition> LoadCatalog(IModHelper helper)
	{
		try
		{
			TownSquareMagicianRoundCatalog townSquareMagicianRoundCatalog = helper.Data.ReadJsonFile<TownSquareMagicianRoundCatalog>("assets/town-square-magician-rounds.json");
			if (townSquareMagicianRoundCatalog?.Rounds != null && townSquareMagicianRoundCatalog.Rounds.Count > 0)
			{
				ValidateCatalogTextLengths(townSquareMagicianRoundCatalog.Rounds);
				ValidateCatalogCount(townSquareMagicianRoundCatalog.Rounds);
				return townSquareMagicianRoundCatalog.Rounds;
			}
		}
		catch (Exception ex)
		{
			_monitor.Log("Failed to load magician round catalog: " + ex.Message, (LogLevel)3);
		}
		return new List<TownSquareMagicianRoundDefinition>
		{
			new TownSquareMagicianRoundDefinition
			{
				Id = "fallback_01",
				Day = 1,
				Mode = "guess_number",
				Prompt = "I am thinking of a whole number between 1 and 10.",
				Answer = "4",
				MinNumber = 1,
				MaxNumber = 10,
				MaxAttempts = 4,
				RewardGold = 90,
				OpeningLine = "A small number today. Listen to the shape of it.",
				VictoryLine = "You caught it cleanly.",
				Clues = new List<string> { "It is even.", "It rests below five." }
			},
			new TownSquareMagicianRoundDefinition
			{
				Id = "fallback_02",
				Day = 2,
				Mode = "guess_word",
				Prompt = "Name the hidden word.",
				Answer = "crow",
				MaxAttempts = 4,
				RewardGold = 90,
				OpeningLine = "A black-winged thing from the fields.",
				VictoryLine = "You heard the right featherbeat.",
				Clues = new List<string> { "It has feathers.", "Farmers chase it from crops.", "It starts with C." }
			}
		};
	}

	private List<TownSquareMagicianRewardDefinition> LoadRewardPool(IModHelper helper)
	{
		try
		{
			TownSquareMagicianRewardCatalog townSquareMagicianRewardCatalog = helper.Data.ReadJsonFile<TownSquareMagicianRewardCatalog>("assets/town-square-magician-rewards.json");
			if (townSquareMagicianRewardCatalog?.Rewards != null && townSquareMagicianRewardCatalog.Rewards.Count > 0)
			{
				return townSquareMagicianRewardCatalog.Rewards.Where((TownSquareMagicianRewardDefinition reward) => !string.IsNullOrWhiteSpace(reward.Id) && !string.IsNullOrWhiteSpace(reward.QualifiedItemId) && reward.Weight > 0).ToList();
			}
		}
		catch (Exception ex)
		{
			_monitor.Log("Failed to load magician reward pool: " + ex.Message, (LogLevel)3);
		}
		return new List<TownSquareMagicianRewardDefinition>();
	}

	private TownSquareMagicianRewardGrant? ResolveRewardGrant(SaveState state, TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		TownSquareMagicianRewardGrant townSquareMagicianRewardGrant = ResolveItemReward(state, progress, round);
		if (townSquareMagicianRewardGrant != null)
		{
			return townSquareMagicianRewardGrant;
		}
		if (round.RewardGold <= 0)
		{
			return null;
		}
		return new TownSquareMagicianRewardGrant
		{
			RewardType = "gold",
			GoldAmount = round.RewardGold,
			DisplayName = $"{round.RewardGold}g",
			Tier = "common"
		};
	}

	private TownSquareMagicianRewardGrant? ResolveItemReward(SaveState state, TownSquareMagicianState progress, TownSquareMagicianRoundDefinition round)
	{
		if (_rewardPool.Count == 0)
		{
			return null;
		}
		string rewardKey = BuildDayKey(state) + ":" + round.Id + ":reward";
		string targetTier = ResolveRewardTier(progress, rewardKey);
		bool grandRewardUnlocked = IsGrandRewardUnlocked(state);
		TownSquareMagicianRewardDefinition townSquareMagicianRewardDefinition = null;
		foreach (string rewardTierFallback in GetRewardTierFallbacks(targetTier))
		{
			townSquareMagicianRewardDefinition = ResolveWeightedRewardForTier(rewardKey, rewardTierFallback, grandRewardUnlocked);
			if (townSquareMagicianRewardDefinition != null)
			{
				break;
			}
		}
		if (townSquareMagicianRewardDefinition == null)
		{
			return null;
		}
		return new TownSquareMagicianRewardGrant
		{
			RewardType = "item",
			QualifiedItemId = townSquareMagicianRewardDefinition.QualifiedItemId,
			Stack = Math.Max(1, townSquareMagicianRewardDefinition.Stack),
			DisplayName = (string.IsNullOrWhiteSpace(townSquareMagicianRewardDefinition.DisplayName) ? townSquareMagicianRewardDefinition.QualifiedItemId : townSquareMagicianRewardDefinition.DisplayName),
			Tier = townSquareMagicianRewardDefinition.Tier
		};
	}

	private static string BuildRewardWinText(TownSquareMagicianRewardGrant? rewardGrant)
	{
		if (rewardGrant == null)
		{
			return string.Empty;
		}
		if (string.Equals(rewardGrant.RewardType, "item", StringComparison.OrdinalIgnoreCase))
		{
			string key = (string.Equals(rewardGrant.Tier, "grand", StringComparison.OrdinalIgnoreCase) ? "magician.feedback.win_reward_grand" : "magician.feedback.win_reward_item");
			return I18n.Get(key, "Take this: " + BuildRewardDisplayText(rewardGrant) + ".", new
			{
				reward = BuildRewardDisplayText(rewardGrant)
			});
		}
		return I18n.Get("magician.feedback.win_reward", $"Well struck. Prize: {rewardGrant.GoldAmount}g.", new
		{
			reward = rewardGrant.GoldAmount
		});
	}

	private static string BuildRewardWinSuffix(TownSquareMagicianRewardGrant? rewardGrant)
	{
		if (rewardGrant == null)
		{
			return string.Empty;
		}
		if (string.Equals(rewardGrant.RewardType, "item", StringComparison.OrdinalIgnoreCase))
		{
			string key = (string.Equals(rewardGrant.Tier, "grand", StringComparison.OrdinalIgnoreCase) ? "magician.feedback.win_reward_grand_suffix" : "magician.feedback.win_reward_item_suffix");
			return I18n.Get(key, "Take this: " + BuildRewardDisplayText(rewardGrant) + ".", new
			{
				reward = BuildRewardDisplayText(rewardGrant)
			});
		}
		return I18n.Get("magician.feedback.win_reward_suffix", $"Prize: {rewardGrant.GoldAmount}g.", new
		{
			reward = rewardGrant.GoldAmount
		});
	}

	public static string BuildRewardDisplayText(TownSquareMagicianRewardGrant? rewardGrant)
	{
		if (rewardGrant == null)
		{
			return string.Empty;
		}
		string text = (rewardGrant.DisplayName ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			text = (string.Equals(rewardGrant.RewardType, "gold", StringComparison.OrdinalIgnoreCase) ? $"{rewardGrant.GoldAmount}g" : rewardGrant.QualifiedItemId);
		}
		return (rewardGrant.Stack > 1) ? $"{rewardGrant.Stack}x {text}" : text;
	}

	private void ValidateCatalogTextLengths(IEnumerable<TownSquareMagicianRoundDefinition> rounds)
	{
		foreach (TownSquareMagicianRoundDefinition round in rounds)
		{
			if (round == null)
			{
				continue;
			}
			WarnIfTooLong(round.Id, "Prompt", round.Prompt);
			WarnIfTooLong(round.Id, "OpeningLine", round.OpeningLine);
			WarnIfTooLong(round.Id, "VictoryLine", round.VictoryLine);
			foreach (string clue in round.Clues)
			{
				WarnIfTooLong(round.Id, "Clue", clue);
				WarnIfGenericClue(round.Id, clue);
			}
		}
	}

	private void ValidateCatalogCount(IEnumerable<TownSquareMagicianRoundDefinition> rounds)
	{
		int num = rounds.Count();
		if (num < 1000)
		{
			_monitor.Log($"Magician catalog has {num} rounds; target is 1000.", (LogLevel)3);
		}
	}

	private void ValidateLocaleOverlayCoverage(string locale)
	{
		Dictionary<string, TownSquareMagicianRoundLocaleEntry> localeOverlayCatalog = GetLocaleOverlayCatalog(locale);
		if (localeOverlayCatalog.Count == 0)
		{
			_monitor.Log("Magician locale overlay '" + locale + "' is missing or empty.", (LogLevel)3);
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(_rounds.Select((TownSquareMagicianRoundDefinition round) => round.Id), StringComparer.OrdinalIgnoreCase);
		foreach (string key in localeOverlayCatalog.Keys)
		{
			if (!hashSet.Contains(key))
			{
				_monitor.Log($"Magician locale overlay '{locale}' has unknown round id '{key}'.", (LogLevel)3);
			}
		}
		foreach (TownSquareMagicianRoundDefinition round in _rounds)
		{
			if (!localeOverlayCatalog.TryGetValue(round.Id, out var value))
			{
				_monitor.Log($"Magician locale overlay '{locale}' is missing round '{round.Id}'.", (LogLevel)3);
			}
			else
			{
				ValidateLocaleOverlayEntry(locale, round, value);
			}
		}
	}

	private void ValidateLocaleOverlayEntry(string locale, TownSquareMagicianRoundDefinition round, TownSquareMagicianRoundLocaleEntry overlay)
	{
		WarnIfTooLong(locale + ":" + round.Id, "Prompt", overlay.Prompt);
		WarnIfTooLong(locale + ":" + round.Id, "OpeningLine", overlay.OpeningLine);
		WarnIfTooLong(locale + ":" + round.Id, "VictoryLine", overlay.VictoryLine);
		WarnIfTooLong(locale + ":" + round.Id, "RevealAnswer", overlay.RevealAnswer);
		WarnIfCorruptedText(locale + ":" + round.Id, "Prompt", overlay.Prompt);
		WarnIfCorruptedText(locale + ":" + round.Id, "OpeningLine", overlay.OpeningLine);
		WarnIfCorruptedText(locale + ":" + round.Id, "VictoryLine", overlay.VictoryLine);
		WarnIfCorruptedText(locale + ":" + round.Id, "RevealAnswer", overlay.RevealAnswer);
		WarnIfLikelyEnglish(locale, round.Id, "Prompt", overlay.Prompt);
		WarnIfLikelyEnglish(locale, round.Id, "OpeningLine", overlay.OpeningLine);
		WarnIfLikelyEnglish(locale, round.Id, "VictoryLine", overlay.VictoryLine);
		foreach (string clue in overlay.Clues)
		{
			WarnIfTooLong(locale + ":" + round.Id, "Clue", clue);
			WarnIfGenericClue(locale + ":" + round.Id, clue);
			WarnIfCorruptedText(locale + ":" + round.Id, "Clue", clue);
			WarnIfLikelyEnglish(locale, round.Id, "Clue", clue);
		}
		if (string.Equals(round.Mode, "guess_word", StringComparison.OrdinalIgnoreCase) && overlay.Answers.Count == 0)
		{
			_monitor.Log($"Magician locale overlay '{locale}' round '{round.Id}' has no localized answers.", (LogLevel)3);
		}
		if (overlay.Clues.Count > 0 && overlay.Clues.Count != round.Clues.Count)
		{
			_monitor.Log($"Magician locale overlay '{locale}' round '{round.Id}' has {overlay.Clues.Count} clues; expected {round.Clues.Count}.", (LogLevel)3);
		}
		WarnIfLocalizedStructuralClueMismatch(locale, round, overlay);
	}

	private TownSquareMagicianRoundDefinition RepairLocalizedStructuralClues(TownSquareMagicianRoundDefinition baseRound, TownSquareMagicianRoundDefinition localized, string locale)
	{
		if (!string.Equals(baseRound.Mode, "guess_word", StringComparison.OrdinalIgnoreCase) || localized.Clues.Count == 0)
		{
			return localized;
		}
		string revealAnswer = GetRevealAnswer(localized);
		if (string.IsNullOrWhiteSpace(revealAnswer))
		{
			return localized;
		}
		List<string> list = new List<string>(localized.Clues);
		for (int i = 0; i < Math.Min(list.Count, baseRound.Clues.Count); i++)
		{
			if (TryBuildExpectedStructuralClue(baseRound.Clues[i], locale, revealAnswer, out string expected))
			{
				list[i] = expected;
			}
		}
		localized.Clues = list;
		return localized;
	}

	private void WarnIfLocalizedStructuralClueMismatch(string locale, TownSquareMagicianRoundDefinition round, TownSquareMagicianRoundLocaleEntry overlay)
	{
		if (!string.Equals(round.Mode, "guess_word", StringComparison.OrdinalIgnoreCase) || overlay.Clues.Count == 0)
		{
			return;
		}
		string text = ((!string.IsNullOrWhiteSpace(overlay.RevealAnswer)) ? overlay.RevealAnswer.Trim() : overlay.Answers.FirstOrDefault((string answer) => !string.IsNullOrWhiteSpace(answer))?.Trim());
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		string locale2 = NormalizeOverlayLocale(locale);
		for (int num = 0; num < Math.Min(overlay.Clues.Count, round.Clues.Count); num++)
		{
			if (TryBuildExpectedStructuralClue(round.Clues[num], locale2, text, out string expected))
			{
				string text2 = overlay.Clues[num]?.Trim() ?? string.Empty;
				if (!string.Equals(text2, expected, StringComparison.Ordinal))
				{
					_monitor.Log($"Magician locale overlay '{locale}' round '{round.Id}' has a localized clue mismatch: expected '{expected}', found '{text2}'.", (LogLevel)3);
				}
			}
		}
	}

	private static bool TryBuildExpectedStructuralClue(string? baseClue, string locale, string visibleAnswer, out string expected)
	{
		expected = string.Empty;
		if (string.IsNullOrWhiteSpace(baseClue) || string.IsNullOrWhiteSpace(visibleAnswer))
		{
			return false;
		}
		string text = baseClue.Trim();
		bool flag = text.StartsWith("The first word starts with ", StringComparison.Ordinal);
		bool flag2 = text.StartsWith("It starts with ", StringComparison.Ordinal);
		if (!flag && !flag2)
		{
			return false;
		}
		string firstVisibleClueCharacter = GetFirstVisibleClueCharacter(visibleAnswer);
		if (string.IsNullOrWhiteSpace(firstVisibleClueCharacter))
		{
			return false;
		}
		if (1 == 0)
		{
		}
		string text2 = locale switch
		{
			"es" => flag ? ("La primera palabra empieza con " + firstVisibleClueCharacter + ".") : ("Empieza con " + firstVisibleClueCharacter + "."), 
			"pt-br" => flag ? ("A primeira palavra começa com " + firstVisibleClueCharacter + ".") : ("Começa com " + firstVisibleClueCharacter + "."), 
			"ja" => "「" + firstVisibleClueCharacter + "」で始まる。", 
			"ko" => "'" + firstVisibleClueCharacter + "'로 시작한다.", 
			"de" => flag ? ("Das erste Wort beginnt mit " + firstVisibleClueCharacter + ".") : ("Es beginnt mit " + firstVisibleClueCharacter + "."), 
			"ru" => flag ? ("Первое слово начинается с " + firstVisibleClueCharacter + ".") : ("Начинается с " + firstVisibleClueCharacter + "."), 
			"fr" => flag ? ("Le premier mot commence par " + firstVisibleClueCharacter + ".") : ("Cela commence par " + firstVisibleClueCharacter + "."), 
			"zh-cn" => "它以“" + firstVisibleClueCharacter + "”开头。", 
			"it" => flag ? ("La prima parola inizia con " + firstVisibleClueCharacter + ".") : ("Inizia con " + firstVisibleClueCharacter + "."), 
			"tr" => flag ? ("İlk kelime " + firstVisibleClueCharacter + " ile başlar.") : (firstVisibleClueCharacter + " ile başlar."), 
			_ => string.Empty, 
		};
		if (1 == 0)
		{
		}
		expected = text2;
		return !string.IsNullOrWhiteSpace(expected);
	}

	private static string GetFirstVisibleClueCharacter(string value)
	{
		string text = value.Trim();
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (!char.IsWhiteSpace(c) && !"\"'“”‘’«»「」『』()[]{}<>".Contains(c))
			{
				return c.ToString();
			}
		}
		return string.Empty;
	}

	private static string NormalizeOverlayLocale(string? locale)
	{
		if (string.IsNullOrWhiteSpace(locale))
		{
			return string.Empty;
		}
		string text = locale.Trim().Replace('_', '-').ToLowerInvariant();
		string text2 = text;
		if (1 == 0)
		{
		}
		string result;
		if (text2 == "zh")
		{
			result = "zh-cn";
		}
		else if (text.StartsWith("zh-", StringComparison.Ordinal))
		{
			result = "zh-cn";
		}
		else if (text.StartsWith("pt-", StringComparison.Ordinal))
		{
			result = "pt-br";
		}
		else
		{
			result = ((!text.Contains('-', StringComparison.Ordinal)) ? text : text.Substring(0, text.IndexOf('-')));
		}
		if (1 == 0)
		{
		}
		return result;
	}

	private void WarnIfGenericClue(string roundId, string clue)
	{
		if (!string.IsNullOrWhiteSpace(clue))
		{
			string text = clue.Trim();
			if (text.StartsWith("It is an item.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is a machine.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is a hat.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is a weapon.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is a villager.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is a tool.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It is footwear.", StringComparison.OrdinalIgnoreCase) || text.StartsWith("It has ", StringComparison.OrdinalIgnoreCase) || text.Equals("It carries a strange vibe.", StringComparison.OrdinalIgnoreCase) || text.Equals("Tiene un aire extrano.", StringComparison.OrdinalIgnoreCase) || text.Equals("Tem um ar estranho.", StringComparison.OrdinalIgnoreCase))
			{
				_monitor.Log($"Magician round '{roundId}' still uses a generic clue: '{text}'", (LogLevel)3);
			}
		}
	}

	private void WarnIfCorruptedText(string roundId, string fieldName, string? text)
	{
		if (!string.IsNullOrWhiteSpace(text) && (text.Contains("??", StringComparison.Ordinal) || text.Contains("\ufffd", StringComparison.Ordinal) || LooksLikeBrokenUtf8Pair(text, 'Ã') || ContainsBrokenQuestionMark(text)))
		{
			_monitor.Log($"Magician round '{roundId}' field '{fieldName}' looks corrupted: '{text}'", (LogLevel)3);
		}
	}

	private static bool LooksLikeBrokenUtf8Pair(string text, char marker)
	{
		for (int i = 0; i < text.Length - 1; i++)
		{
			if (text[i] == marker)
			{
				char c = text[i + 1];
				if ((c >= '\u0080' && c <= '¿') || char.IsLetter(c))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool ContainsBrokenQuestionMark(string text)
	{
		for (int i = 1; i < text.Length - 1; i++)
		{
			if (text[i] == '?' && char.IsLetter(text[i - 1]) && char.IsLetter(text[i + 1]))
			{
				return true;
			}
		}
		return false;
	}

	private void WarnIfLikelyEnglish(string locale, string roundId, string fieldName, string? text)
	{
		if (!string.IsNullOrWhiteSpace(text) && EnglishLeakSensitiveLocales.Contains(locale) && AsciiWordPattern.IsMatch(text))
		{
			_monitor.Log($"Magician locale overlay '{locale}' round '{roundId}' field '{fieldName}' still looks English: '{text}'", (LogLevel)3);
		}
	}

	private List<TownSquareMagicianRoundDefinition> GetOrderedRoundsForDay(SaveState state)
	{
		string key = BuildDayKey(state);
		List<TownSquareMagicianRoundDefinition> list = _rounds.OrderBy((TownSquareMagicianRoundDefinition round) => round.Id, StringComparer.OrdinalIgnoreCase).ToList();
		uint num = (uint)ComputeStablePositiveValue(key, "round-order");
		if (num == 0)
		{
			num = 2654435769u;
		}
		for (int num2 = list.Count - 1; num2 > 0; num2--)
		{
			num = NextStableShuffleValue(num);
			int num3 = (int)(num % (uint)(num2 + 1));
			List<TownSquareMagicianRoundDefinition> list2 = list;
			int index = num2;
			int index2 = num3;
			TownSquareMagicianRoundDefinition value = list[num3];
			TownSquareMagicianRoundDefinition value2 = list[num2];
			list2[index] = value;
			list[index2] = value2;
		}
		return list;
	}

	private static string BuildDayKey(SaveState state)
	{
		return $"{Math.Max(1, state.Calendar.Year)}:{(state.Calendar.Season ?? string.Empty).Trim().ToLowerInvariant()}:{Math.Max(1, state.Calendar.Day)}";
	}

	private string ResolveRewardTier(TownSquareMagicianState progress, string rewardKey)
	{
		if (progress.GrandDryRewardDays >= 119)
		{
			return "grand";
		}
		string text = ResolveRewardTierFromOdds(rewardKey);
		if (progress.RareDryRewardDays >= 6 && GetRewardTierRank(text) < GetRewardTierRank("rare"))
		{
			return "rare";
		}
		return text;
	}

	private string ResolveRewardTierFromOdds(string rewardKey)
	{
		int num = ComputeStablePositiveValue(rewardKey, "tier") % 100;
		if (num == 0)
		{
			return "grand";
		}
		if (num < 5)
		{
			return "rare";
		}
		if (num < 25)
		{
			return "uncommon";
		}
		return "common";
	}

	private static void UpdateRewardPity(TownSquareMagicianState progress, TownSquareMagicianRewardGrant rewardGrant)
	{
		string text = (rewardGrant.Tier ?? string.Empty).Trim().ToLowerInvariant();
		if (text == "grand")
		{
			progress.RareDryRewardDays = 0;
			progress.GrandDryRewardDays = 0;
		}
		else if (text == "rare")
		{
			progress.RareDryRewardDays = 0;
			progress.GrandDryRewardDays++;
		}
		else
		{
			progress.RareDryRewardDays++;
			progress.GrandDryRewardDays++;
		}
	}

	private static int GetRewardTierRank(string tier)
	{
		string text = (tier ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		int result = text switch
		{
			"grand" => 4, 
			"rare" => 3, 
			"uncommon" => 2, 
			_ => 1, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static bool IsGrandRewardUnlocked(SaveState state)
	{
		bool flag = Math.Max(1, state.Calendar.Year) >= 2;
		Farmer player = Game1.player;
		bool flag2 = player != null && player.deepestMineLevel >= 120;
		return flag & flag2;
	}

	private static IEnumerable<string> GetRewardTierFallbacks(string targetTier)
	{
		string text = targetTier.ToLowerInvariant();
		if (1 == 0)
		{
		}
		string[] result = text switch
		{
			"grand" => new string[4] { "grand", "rare", "uncommon", "common" }, 
			"rare" => new string[3] { "rare", "uncommon", "common" }, 
			"uncommon" => new string[2] { "uncommon", "common" }, 
			_ => new string[1] { "common" }, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private TownSquareMagicianRewardDefinition? ResolveWeightedRewardForTier(string rewardKey, string tier, bool grandRewardUnlocked)
	{
		List<TownSquareMagicianRewardDefinition> list = (from entry in _rewardPool
			where string.Equals(entry.Tier, tier, StringComparison.OrdinalIgnoreCase) && entry.Weight > 0 && (grandRewardUnlocked || !entry.RequiresGrandUnlock)
			orderby ComputeStableRoundWeight(rewardKey, entry.Id)
			select entry).ThenBy((TownSquareMagicianRewardDefinition entry) => entry.Id, StringComparer.OrdinalIgnoreCase).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		int num = list.Sum((TownSquareMagicianRewardDefinition entry) => Math.Max(1, entry.Weight));
		int num2 = ComputeStablePositiveValue(rewardKey, tier + ":pick") % num;
		int num3 = 0;
		foreach (TownSquareMagicianRewardDefinition item in list)
		{
			num3 += Math.Max(1, item.Weight);
			if (num2 < num3)
			{
				return item;
			}
		}
		return list[list.Count - 1];
	}

	private static int ComputeStablePositiveValue(string key, string salt)
	{
		return ComputeStableRoundWeight(key, salt) & 0x7FFFFFFF;
	}

	private static uint NextStableShuffleValue(uint state)
	{
		state ^= state << 13;
		state ^= state >> 17;
		state ^= state << 5;
		return (state == 0) ? 2738958700u : state;
	}

	private void WarnIfTooLong(string roundId, string fieldName, string? text)
	{
		string value = ClampBubbleText(text);
		if (!string.IsNullOrWhiteSpace(text) && text.Trim().Length > 50)
		{
			_monitor.Log($"Magician round '{roundId}' field '{fieldName}' exceeds {50} chars and will be clamped: '{value}'", (LogLevel)1);
		}
	}
}
