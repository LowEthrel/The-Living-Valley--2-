using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using StardewLivingRPG.Config;
using StardewLivingRPG.Integrations;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewModdingAPI;

namespace StardewLivingRPG.Systems;

public sealed class NewspaperService
{
	private readonly record struct EventArticleDraft(TownMemoryEvent Event, NewspaperArticle Article);

	private const int MinDailyArticles = 1;

	private const int MaxDailyArticles = 5;

	private const int MaxEventArticles = 1;

	private const int EventArticleRewriteTimeoutSeconds = 8;

	private const int EventArticleRewriteMaxTitleLength = 80;

	private const int EventArticleRewriteMaxContentLength = 420;

	private const float EventRewriteDuplicateSimilarityThreshold = 0.9f;

	private const string TownReporterByline = "Town Reporter";

	private const string LegacyTownReporterByline = "Town Report";

	private Player2Client? _player2;

	private OpenRouterClient? _openRouter;

	private Func<bool>? _useOpenRouter;

	private Func<bool>? _openRouterHeadlineGate;

	private Action<Exception>? _openRouterFailureReporter;

	private TownProfile _townProfile = TownProfileResolver.ResolveForLocation(null);

	private IReadOnlyCollection<string> _knownNames = Array.Empty<string>();

	private IReadOnlyList<NewspaperFact> _lastWorldFacts = Array.Empty<NewspaperFact>();

	private readonly IMonitor _monitor;

	private const int OpenRouterNewspaperBodyTimeoutSeconds = 150;

	public const string AddonEventTag = "addon";

	public static readonly HashSet<string> GameRecordedEventTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "world_event", "source_live_event", "family", "addon" };

	private static readonly HashSet<string> VillagerTalkEventKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "market", "social", "nature", "incident", "community" };

	private static readonly string[] StoryKindCycle = new string[5] { "festival", "farm", "birthday", "almanac", "weather" };

	private static readonly Regex HeadlineMetaLabelPattern = new Regex("^[A-Za-z][A-Za-z ]{0,40}\\s*:\\s*(all\\s+)?(safe|ok|okay|clear|complete|fine|normal|calm|quiet|good)\\s*[.!]?\\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private static readonly Regex HeadlineAllCapsPattern = new Regex("^[A-Z]{3,}[!.]?$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

	private bool UseOpenRouterHeadlines
	{
		get
		{
			Func<bool>? useOpenRouter = _useOpenRouter;
			return useOpenRouter != null && useOpenRouter() && (_openRouter?.IsConfigured ?? false);
		}
	}

	private bool CanWriteNewspaperBodyWithAi => _player2 != null && (!UseOpenRouterHeadlines || _openRouterHeadlineGate == null || !_openRouterHeadlineGate());

	public NewspaperService(IMonitor monitor, Player2Client? player2 = null, OpenRouterClient? openRouter = null, Func<bool>? useOpenRouter = null, Func<bool>? openRouterHeadlineGate = null, Action<Exception>? openRouterFailureReporter = null)
	{
		_monitor = monitor;
		_player2 = player2;
		_openRouter = openRouter;
		_useOpenRouter = useOpenRouter;
		_openRouterHeadlineGate = openRouterHeadlineGate;
		_openRouterFailureReporter = openRouterFailureReporter;
	}

	private async Task<List<NewspaperArticle>> RequestGeneratedArticlesAsync(GenerateArticlesRequest request)
	{
		if (!UseOpenRouterHeadlines)
		{
			return await _player2.GenerateArticlesAsync(request, default);
		}
		using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(150.0));
		return await _player2.GenerateArticlesWithChatAsync(_openRouter, request, cts.Token);
	}

	private async Task<RewrittenNewspaperEventArticle?> RequestEventRewriteAsync(RewriteNewspaperEventArticleRequest request, CancellationToken ct)
	{
		return (!UseOpenRouterHeadlines) ? (await _player2.TryRewriteNewspaperEventArticleAsync(request, ct)) : (await _player2.TryRewriteNewspaperEventArticleWithChatAsync(_openRouter, request, ct));
	}

	private async Task<List<string>> RequestMarketOutlookHintsAsync(GenerateMarketOutlookRequest request)
	{
		if (!UseOpenRouterHeadlines)
		{
			return await _player2.GenerateMarketOutlookHintsAsync(request, CancellationToken.None);
		}
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(150.0));
			return await _player2.GenerateMarketOutlookHintsWithChatAsync(_openRouter, request, cts.Token);
		}
		catch (Exception ex)
		{
			_openRouterFailureReporter?.Invoke(ex);
			_monitor.Log("Market outlook via OpenRouter failed: " + ex.Message, (LogLevel)0);
			return new List<string>();
		}
	}

	private static string BuildQuietDayHeadline(TownProfile townProfile)
	{
		return "Quiet Day in " + townProfile.CanonTown;
	}

	public async Task<NewspaperIssue> BuildIssueAsync(SaveState state, string? anchorNote = null, Player2Client? player2 = null, TownProfile? townProfile = null, bool includeMarket = true, IReadOnlyList<NewspaperFact>? worldFacts = null, IReadOnlyCollection<string>? knownNames = null)
	{
		if (player2 != null)
		{
			_player2 = player2;
		}
		if (townProfile != null)
		{
			_townProfile = townProfile;
		}
		_knownNames = knownNames ?? Array.Empty<string>();
		_lastWorldFacts = worldFacts ?? Array.Empty<NewspaperFact>();
		_monitor.Log("BuildIssueAsync: Starting, _player2 is " + ((_player2 != null) ? "NOT null" : "null"), (LogLevel)0);
		NewspaperIssue issue = new NewspaperIssue
		{
			Day = state.Calendar.Day,
			Headline = BuildQuietDayHeadline(_townProfile),
			Sections = new List<string>(),
			PredictiveHints = new List<string>(),
			MarketSections = new List<NewspaperMarketLine>(),
			MarketHintFallbacks = new List<NewspaperMarketLine>(),
			Articles = new List<NewspaperArticle>()
		};
		foreach (NewspaperArticle article in await RewriteEventArticlesAsync(drafts: GenerateEventArticles(state, state.Calendar.Day - 1), state: state))
		{
			if (issue.Articles.Count < 5)
			{
				issue.Articles.Add(article);
			}
		}
		int fillerCount = Math.Max(0, 1 - issue.Articles.Count);
		foreach (NewspaperArticle article2 in await WriteFactStoriesAsync(state, PickStoryFacts(state, worldFacts, fillerCount)))
		{
			if (issue.Articles.Count < 5)
			{
				issue.Articles.Add(article2);
			}
		}
		NewspaperArticle opinion = await WriteOpinionColumnAsync(state, issue.Articles.FirstOrDefault());
		if (opinion != null && issue.Articles.Count < 5)
		{
			issue.Articles.Add(opinion);
		}
		foreach (NewspaperArticle article3 in GenerateVillagerTalkFromEvents(state, state.Calendar.Day - 1))
		{
			if (issue.Articles.Count < 5)
			{
				issue.Articles.Add(article3);
			}
		}
		List<NewspaperArticle> todayNpcArticles = state.Newspaper.Articles.Where((NewspaperArticle a) => a.Day == state.Calendar.Day && a.ExpirationDay >= state.Calendar.Day).ToList();
		foreach (NewspaperArticle article4 in todayNpcArticles)
		{
			if (issue.Articles.Count < 5)
			{
				issue.Articles.Add(article4);
			}
		}
		NewspaperIssue newspaperIssue = issue;
		newspaperIssue.Headline = await SelectHeadlineAsync(issue.Articles.Where((NewspaperArticle a) => !a.IsNpcPublished && !a.IsOpinion).ToList(), state);
		CropTrendEntry topDown = (includeMarket ? GetTopDown(state) : null);
		CropTrendEntry topUp = (includeMarket ? GetTopUp(state) : null);
		if (topDown != null)
		{
			issue.MarketSections.Add(BuildMarketLine("market_down", topDown));
		}
		if (topUp != null)
		{
			issue.MarketSections.Add(BuildMarketLine("market_up", topUp));
		}
		if (!string.IsNullOrWhiteSpace(anchorNote))
		{
			issue.Sections.Add(anchorNote);
		}
		string townCurrents = InterestTextHelper.BuildTownCurrentsSection(state);
		if (!string.IsNullOrWhiteSpace(townCurrents))
		{
			issue.Sections.Add(townCurrents);
		}
		if (includeMarket)
		{
			List<string> marketOutlook = await GenerateDynamicMarketOutlookHintsAsync(state);
			if (marketOutlook.Count > 0)
			{
				issue.PredictiveHints.AddRange(marketOutlook);
			}
			else
			{
				issue.MarketHintFallbacks.AddRange(BuildPressTimeMarketOutlookFallback(state));
			}
		}
		SanitizeIssueText(issue);
		return issue;
	}

	private static void SanitizeIssueText(NewspaperIssue issue)
	{
		issue.Headline = SkinTextSanitizer.Sanitize(issue.Headline);
		for (int i = 0; i < issue.Sections.Count; i++)
		{
			issue.Sections[i] = SkinTextSanitizer.Sanitize(issue.Sections[i]);
		}
		for (int j = 0; j < issue.PredictiveHints.Count; j++)
		{
			issue.PredictiveHints[j] = SkinTextSanitizer.Sanitize(issue.PredictiveHints[j]);
		}
		foreach (NewspaperArticle article in issue.Articles)
		{
			article.Title = SkinTextSanitizer.Sanitize(article.Title);
			article.Content = SkinTextSanitizer.Sanitize(article.Content);
		}
	}

	private static List<EventArticleDraft> GenerateEventArticles(SaveState state, int yesterday)
	{
		return (from e in (from e in state.TownMemory.Events
				where e.Day == yesterday && IsGameRecordedEvent(e)
				orderby string.Equals(e.Kind, "pass_out", StringComparison.OrdinalIgnoreCase) descending, string.Equals(e.Visibility, "public", StringComparison.OrdinalIgnoreCase) descending, e.Severity descending
				select e).Take(1)
			select new EventArticleDraft(e, new NewspaperArticle
			{
				Title = BuildEventArticleTitle(e),
				Content = BuildEventArticleContent(e),
				Category = "community",
				SourceNpc = "Town Reporter",
				Day = state.Calendar.Day,
				ExpirationDay = state.Calendar.Day + 3
			})).ToList();
	}

	private static bool IsGameRecordedEvent(TownMemoryEvent townEvent)
	{
		if (string.Equals(townEvent.Kind, "pass_out", StringComparison.OrdinalIgnoreCase) || string.Equals(townEvent.Kind, "fainting", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (HasEventTag(townEvent, "addon"))
		{
			return townEvent.Severity >= 2;
		}
		return townEvent.Tags.Any((string tag) => GameRecordedEventTags.Contains(tag));
	}

	private static bool HasEventTag(TownMemoryEvent townEvent, string tag)
	{
		return townEvent.Tags.Any((string t) => string.Equals(t, tag, StringComparison.OrdinalIgnoreCase));
	}

	private static string BuildEventArticleContent(TownMemoryEvent townEvent)
	{
		string text = EnsureSentence((townEvent.Summary ?? string.Empty).Trim());
		if (string.Equals(townEvent.Kind, "pass_out", StringComparison.OrdinalIgnoreCase))
		{
			return text + " Town responders assisted and escorted " + ResolvePassOutSubject(townEvent.Summary ?? string.Empty) + " home safely.";
		}
		if (string.Equals(townEvent.Kind, "fainting", StringComparison.OrdinalIgnoreCase))
		{
			return text + " They were brought to safety by a rescue operation.";
		}
		return text + " Residents say the news spread quickly through town.";
	}

	private static string ResolvePassOutSubject(string summary)
	{
		if (string.IsNullOrWhiteSpace(summary))
		{
			return "the farmer";
		}
		string text = summary.Trim();
		if (!text.StartsWith("Farmer ", StringComparison.OrdinalIgnoreCase))
		{
			return "the farmer";
		}
		int num = text.IndexOf(" was ", StringComparison.OrdinalIgnoreCase);
		if (num <= 0)
		{
			return "the farmer";
		}
		string text2 = text.Substring(0, num).Trim();
		return string.IsNullOrWhiteSpace(text2) ? "the farmer" : text2;
	}

	private static string BuildEventArticleTitle(TownMemoryEvent townEvent)
	{
		if (string.Equals(townEvent.Kind, "pass_out", StringComparison.OrdinalIgnoreCase))
		{
			return "Late-Night Collapse Reported";
		}
		if (string.Equals(townEvent.Kind, "fainting", StringComparison.OrdinalIgnoreCase))
		{
			return "Farmer Faints in the Caves";
		}
		if (HasEventTag(townEvent, "marriage"))
		{
			return "Wedding Bells";
		}
		if (HasEventTag(townEvent, "child"))
		{
			return "A New Arrival";
		}
		if (HasEventTag(townEvent, "festival"))
		{
			return "Festival Report";
		}
		if (string.Equals(townEvent.Kind, "chirp_viral", StringComparison.OrdinalIgnoreCase))
		{
			return "Trending on Chirp";
		}
		if (HasEventTag(townEvent, "addon"))
		{
			return QuestTextHelper.PrettyName(townEvent.Kind);
		}
		return "Seen Around Town";
	}

	private static List<NewspaperArticle> GenerateVillagerTalkFromEvents(SaveState state, int yesterday)
	{
		TownMemoryEvent townMemoryEvent = (from e in state.TownMemory.Events
			where e.Day == yesterday && !IsGameRecordedEvent(e) && !string.IsNullOrWhiteSpace(e.SourceNpc) && !string.IsNullOrWhiteSpace(e.Summary) && VillagerTalkEventKinds.Contains(e.Kind) && !HasEventTag(e, "ambient")
			orderby string.Equals(e.Visibility, "public", StringComparison.OrdinalIgnoreCase) descending, e.Severity descending
			select e).FirstOrDefault();
		if (townMemoryEvent == null)
		{
			return new List<NewspaperArticle>();
		}
		return new List<NewspaperArticle>
		{
			new NewspaperArticle
			{
				Title = "Word Around Town",
				Content = EnsureSentence(townMemoryEvent.Summary.Trim()),
				Category = "social",
				SourceNpc = townMemoryEvent.SourceNpc.Trim(),
				IsNpcPublished = true,
				Day = state.Calendar.Day,
				ExpirationDay = state.Calendar.Day + 1
			}
		};
	}

	private async Task<List<NewspaperArticle>> RewriteEventArticlesAsync(SaveState state, List<EventArticleDraft> drafts)
	{
		if (drafts.Count == 0)
		{
			return new List<NewspaperArticle>();
		}
		List<NewspaperArticle> rewrittenArticles = new List<NewspaperArticle>(drafts.Count);
		foreach (EventArticleDraft draft in drafts)
		{
			rewrittenArticles.Add(await RewriteSingleEventArticleAsync(state, draft.Event, draft.Article));
		}
		return rewrittenArticles;
	}

	private async Task<NewspaperArticle> RewriteSingleEventArticleAsync(SaveState state, TownMemoryEvent townEvent, NewspaperArticle sourceArticle)
	{
		NewspaperArticle fallback = RewriteEventArticleFallback(townEvent, sourceArticle);
		if (!CanWriteNewspaperBodyWithAi)
		{
			_monitor.Log("Event rewrite skipped: AI provider unavailable for kind '" + townEvent.Kind + "'.", (LogLevel)0);
			return fallback;
		}
		RewriteNewspaperEventArticleRequest request = BuildEventArticleRewriteRequest(state, townEvent, sourceArticle, includeOriginalDraft: true);
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
			RewrittenNewspaperEventArticle rewritten = await RequestEventRewriteAsync(request, cts.Token);
			if (rewritten == null)
			{
				_monitor.Log($"Event rewrite fallback used: Player2 returned empty rewrite (kind={townEvent.Kind}, day={townEvent.Day}).", (LogLevel)1);
				return fallback;
			}
			if (IsLowQualityRewriteBody(rewritten, sourceArticle))
			{
				_monitor.Log("Event rewrite low-quality body detected; retrying without original draft context (kind=" + townEvent.Kind + ").", (LogLevel)1);
				RewriteNewspaperEventArticleRequest retryRequest = BuildEventArticleRewriteRequest(state, townEvent, sourceArticle, includeOriginalDraft: false);
				using CancellationTokenSource retryCts = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
				RewrittenNewspaperEventArticle retryRewrite = await RequestEventRewriteAsync(retryRequest, retryCts.Token);
				if (retryRewrite == null || IsLowQualityRewriteBody(retryRewrite, sourceArticle))
				{
					_monitor.Log($"Event rewrite fallback used: low-quality body after retry (kind={townEvent.Kind}, day={townEvent.Day}).", (LogLevel)1);
					return fallback;
				}
				rewritten = retryRewrite;
			}
			if (!TryBuildValidatedRewrittenEventArticle(townEvent, sourceArticle, rewritten, out NewspaperArticle validated))
			{
				_monitor.Log($"Event rewrite fallback used: rewrite validation failed (kind={townEvent.Kind}, day={townEvent.Day}, location={townEvent.Location}).", (LogLevel)1);
				return fallback;
			}
			if (IsNearDuplicateRewrite(validated.Content, sourceArticle.Content))
			{
				_monitor.Log("Event rewrite duplicate body detected; retrying without original draft context (kind=" + townEvent.Kind + ").", (LogLevel)1);
				RewriteNewspaperEventArticleRequest retryRequest2 = BuildEventArticleRewriteRequest(state, townEvent, sourceArticle, includeOriginalDraft: false);
				using CancellationTokenSource retryCts2 = new CancellationTokenSource(TimeSpan.FromSeconds(8.0));
				RewrittenNewspaperEventArticle retryRewrite2 = await RequestEventRewriteAsync(retryRequest2, retryCts2.Token);
				if (retryRewrite2 != null && TryBuildValidatedRewrittenEventArticle(townEvent, sourceArticle, retryRewrite2, out NewspaperArticle retriedValidated) && !IsNearDuplicateRewrite(retriedValidated.Content, sourceArticle.Content))
				{
					_monitor.Log($"Event rewrite applied via Player2 after duplicate retry (kind={townEvent.Kind}, title='{retriedValidated.Title}').", (LogLevel)1);
					return retriedValidated;
				}
				_monitor.Log($"Event rewrite fallback used: duplicate body after retry (kind={townEvent.Kind}, day={townEvent.Day}).", (LogLevel)1);
				return fallback;
			}
			_monitor.Log($"Event rewrite applied via Player2 (kind={townEvent.Kind}, title='{validated.Title}').", (LogLevel)1);
			return validated;
		}
		catch (Exception ex)
		{
			if (UseOpenRouterHeadlines)
			{
				_openRouterFailureReporter?.Invoke(ex);
			}
			_monitor.Log("Event rewrite failed for kind '" + townEvent.Kind + "': " + ex.Message, (LogLevel)0);
			return fallback;
		}
	}

	private static RewriteNewspaperEventArticleRequest BuildEventArticleRewriteRequest(SaveState state, TownMemoryEvent townEvent, NewspaperArticle sourceArticle, bool includeOriginalDraft)
	{
		return new RewriteNewspaperEventArticleRequest
		{
			Context = new NewspaperEventRewriteContext
			{
				Season = state.Calendar.Season,
				Day = state.Calendar.Day,
				Year = state.Calendar.Year,
				EventDay = townEvent.Day,
				EventKind = townEvent.Kind,
				EventLocation = townEvent.Location,
				EventVisibility = townEvent.Visibility,
				EventSeverity = Math.Clamp(townEvent.Severity, 1, 5),
				SourceSummary = (townEvent.Summary ?? string.Empty).Trim(),
				RequiredDayLabel = CalendarDisplayHelper.FormatWeekdayDayWithSeasonYear(townEvent.Day),
				OriginalTitle = (includeOriginalDraft ? sourceArticle.Title : string.Empty),
				OriginalContent = (includeOriginalDraft ? sourceArticle.Content : string.Empty)
			}
		};
	}

	private bool TryBuildValidatedRewrittenEventArticle(TownMemoryEvent sourceEvent, NewspaperArticle sourceArticle, RewrittenNewspaperEventArticle? rewritten, out NewspaperArticle validated)
	{
		validated = sourceArticle;
		if (rewritten == null)
		{
			return false;
		}
		string text = SanitizeRewriteText(rewritten.Title, 80);
		if (string.IsNullOrWhiteSpace(text))
		{
			text = SanitizeRewriteText(sourceArticle.Title, 80);
		}
		string text2 = SanitizeRewriteText(rewritten.Content, 420);
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return false;
		}
		string facts = $"{sourceEvent.Summary} {sourceEvent.Location} {CalendarDisplayHelper.FormatWeekdayDayWithSeasonYear(sourceEvent.Day)} {sourceArticle.Title} {sourceArticle.Content} {_townProfile.CanonTown}";
		if (!NewspaperFactCheck.IsGrounded(text, facts, _knownNames, checkCapitalizedWords: false) || !NewspaperFactCheck.IsGrounded(text2, facts, _knownNames, checkCapitalizedWords: true))
		{
			_monitor.Log("Event rewrite rejected: adds names, places or numbers not in the event (title='" + text + "').", (LogLevel)1);
			return false;
		}
		text2 = EnforceRequiredEventFacts(text, text2, sourceEvent);
		validated = new NewspaperArticle
		{
			Title = text,
			Content = text2,
			Category = sourceArticle.Category,
			SourceNpc = sourceArticle.SourceNpc,
			IsNpcPublished = sourceArticle.IsNpcPublished,
			Day = sourceArticle.Day,
			ExpirationDay = sourceArticle.ExpirationDay
		};
		return true;
	}

	private static string EnforceRequiredEventFacts(string title, string content, TownMemoryEvent sourceEvent)
	{
		string text = SanitizeRewriteText(content, 420);
		string text2 = (sourceEvent.Summary ?? string.Empty).Trim();
		if (!string.IsNullOrWhiteSpace(text2) && !ContainsNormalizedSubstring(text, text2))
		{
			text = SanitizeRewriteText(text + " " + EnsureSentence(text2), 420);
		}
		string text3 = CalendarDisplayHelper.FormatWeekdayDayWithSeasonYear(sourceEvent.Day);
		string text4 = (sourceEvent.Location ?? string.Empty).Trim();
		if (!ContainsNormalizedSubstring(text, text3))
		{
			string text5 = (string.IsNullOrWhiteSpace(text4) ? ("It was recorded on " + text3 + ".") : $"It was recorded on {text3} in {text4}.");
			text = SanitizeRewriteText(text + " " + text5, 420);
		}
		else if (!string.IsNullOrWhiteSpace(text4) && !ContainsNormalizedSubstring(title + " " + text, text4))
		{
			text = SanitizeRewriteText(text + " Location: " + text4 + ".", 420);
		}
		if (!ContainsNormalizedSubstring(text, text3) || (!string.IsNullOrWhiteSpace(text2) && !ContainsNormalizedSubstring(text, text2)) || (!string.IsNullOrWhiteSpace(text4) && !ContainsNormalizedSubstring(title + " " + text, text4)))
		{
			string value = (string.IsNullOrWhiteSpace(text4) ? string.Empty : (" in " + text4));
			text = SanitizeRewriteText($"{EnsureSentence(text2)} It was recorded on {text3}{value}.", 420);
		}
		return text;
	}

	private NewspaperArticle RewriteEventArticleFallback(TownMemoryEvent townEvent, NewspaperArticle sourceArticle)
	{
		string value = EnsureSentence(sourceArticle.Content);
		if (string.IsNullOrWhiteSpace(value))
		{
			value = EnsureSentence((townEvent.Summary ?? string.Empty).Trim());
		}
		string value2 = CalendarDisplayHelper.FormatWeekdayDayWithSeasonYear(townEvent.Day);
		string value3 = (string.IsNullOrWhiteSpace(townEvent.Location) ? _townProfile.CanonTown : townEvent.Location.Trim());
		string text = SanitizeRewriteText($"{value} It was recorded on {value2} in {value3}.", 420);
		return new NewspaperArticle
		{
			Title = sourceArticle.Title,
			Content = (string.IsNullOrWhiteSpace(text) ? sourceArticle.Content : text),
			Category = sourceArticle.Category,
			SourceNpc = sourceArticle.SourceNpc,
			IsNpcPublished = sourceArticle.IsNpcPublished,
			Day = sourceArticle.Day,
			ExpirationDay = sourceArticle.ExpirationDay
		};
	}

	private static string EnsureSentence(string text)
	{
		string text2 = SanitizeRewriteText(text, 420);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return string.Empty;
		}
		if (text2.EndsWith(".", StringComparison.Ordinal) || text2.EndsWith("!", StringComparison.Ordinal) || text2.EndsWith("?", StringComparison.Ordinal))
		{
			return text2;
		}
		return text2 + ".";
	}

	private static string SanitizeRewriteText(string? text, int maxLength)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal).Trim();
		while (text2.Contains("  ", StringComparison.Ordinal))
		{
			text2 = text2.Replace("  ", " ", StringComparison.Ordinal);
		}
		if (text2.Length > maxLength)
		{
			text2 = text2.Substring(0, maxLength - 3).TrimEnd() + "...";
		}
		return text2;
	}

	private static bool ContainsNormalizedSubstring(string text, string expectedSegment)
	{
		string text2 = NormalizeForValidation(text);
		string value = NormalizeForValidation(expectedSegment);
		if (string.IsNullOrWhiteSpace(value))
		{
			return true;
		}
		return text2.Contains(value, StringComparison.Ordinal);
	}

	private static string NormalizeForValidation(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder(value.Length);
		bool flag = false;
		string text = value.ToLowerInvariant();
		foreach (char c in text)
		{
			if (char.IsLetterOrDigit(c))
			{
				stringBuilder.Append(c);
				flag = false;
				continue;
			}
			bool flag2 = char.IsWhiteSpace(c);
			bool flag3 = flag2;
			if (!flag3)
			{
				bool flag4;
				switch (c)
				{
				case '-':
				case '/':
				case ':':
				case '_':
					flag4 = true;
					break;
				default:
					flag4 = false;
					break;
				}
				flag3 = flag4;
			}
			if (flag3 && !flag)
			{
				stringBuilder.Append(' ');
				flag = true;
			}
		}
		return stringBuilder.ToString().Trim();
	}

	private static bool IsNearDuplicateRewrite(string rewrittenContent, string sourceContent)
	{
		string text = NormalizeForValidation(rewrittenContent);
		string text2 = NormalizeForValidation(sourceContent);
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return false;
		}
		if (string.Equals(text, text2, StringComparison.Ordinal))
		{
			return true;
		}
		HashSet<string> hashSet = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
		HashSet<string> hashSet2 = text2.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
		if (hashSet.Count == 0 || hashSet2.Count == 0)
		{
			return false;
		}
		int num = hashSet.Intersect(hashSet2, StringComparer.Ordinal).Count();
		float num2 = (float)num / (float)Math.Max(hashSet.Count, hashSet2.Count);
		return num2 >= 0.9f;
	}

	private static bool IsLowQualityRewriteBody(RewrittenNewspaperEventArticle rewritten, NewspaperArticle sourceArticle)
	{
		string text = (rewritten.Content ?? string.Empty).Trim();
		string value = (rewritten.Title ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return true;
		}
		if (!string.IsNullOrWhiteSpace(value) && text.Equals(value, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		int num = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
		if (num < 8)
		{
			return true;
		}
		return IsNearDuplicateRewrite(text, sourceArticle.Content);
	}

	private static List<NewspaperFact> PickStoryFacts(SaveState state, IReadOnlyList<NewspaperFact>? worldFacts, int count)
	{
		if (worldFacts == null || worldFacts.Count == 0 || count <= 0)
		{
			return new List<NewspaperFact>();
		}
		int num = Math.Abs(state.Calendar.Day);
		HashSet<string> hashSet = (from a in state.Newspaper.Issues.Where((NewspaperIssue i) => i.Day == state.Calendar.Day - 1).SelectMany((NewspaperIssue i) => i.Articles)
			select a.StoryKind into k
			where !string.IsNullOrWhiteSpace(k)
			select k).ToHashSet(StringComparer.Ordinal);
		List<NewspaperFact> picked = worldFacts.Where((NewspaperFact f) => f.IsToday).Take(count).ToList();
		bool[] array = new bool[2] { true, false };
		foreach (bool flag in array)
		{
			for (int num3 = 0; num3 < StoryKindCycle.Length; num3++)
			{
				if (picked.Count >= count)
				{
					break;
				}
				string kind = StoryKindCycle[(num + num3) % StoryKindCycle.Length];
				if (!flag || !hashSet.Contains(kind))
				{
					List<NewspaperFact> list = worldFacts.Where((NewspaperFact f) => f.Kind == kind && !picked.Contains(f)).ToList();
					if (list.Count > 0)
					{
						picked.Add(list[num / StoryKindCycle.Length % list.Count]);
					}
				}
			}
		}
		return picked;
	}

	private async Task<List<NewspaperArticle>> WriteFactStoriesAsync(SaveState state, List<NewspaperFact> facts)
	{
		List<NewspaperArticle> stories = facts.Select((NewspaperFact f) => BuildFactStory(state, f.Title, f.Content, f.Category, f.Kind)).ToList();
		foreach (NewspaperFact fact in facts)
		{
			_monitor.Log("Fact story source: " + fact.Title + ": " + fact.Content, (LogLevel)0);
		}
		if (facts.Count > 0)
		{
			_monitor.Log("Fact story candidates: " + string.Join(" | ", _lastWorldFacts.Select((NewspaperFact f) => "[" + f.Kind + "] " + f.Content)), (LogLevel)0);
		}
		if (stories.Count == 0 || !CanWriteNewspaperBodyWithAi)
		{
			return stories;
		}
		TownProfile townProfile = _townProfile;
		GenerateArticlesRequest request = new GenerateArticlesRequest
		{
			ShortName = "Editor",
			Name = townProfile.NewspaperEditorName,
			CharacterDescription = "Writes supplied town facts up as short, warm newspaper stories without adding any new facts.",
			SystemPrompt = "Write the supplied facts up as short, warm in-world newspaper stories for " + townProfile.CanonTown + ". Never add names, places, numbers or events that are not in the facts. " + I18n.BuildPromptLanguageInstruction(),
			KeepGameState = true,
			Context = new ArticleGenerationContext
			{
				Season = state.Calendar.Season,
				Day = state.Calendar.Day,
				Year = state.Calendar.Year,
				Facts = facts.Select((NewspaperFact f) => f.Content).ToList(),
				Count = Math.Clamp(facts.Count, 1, 2)
			}
		};
		List<NewspaperArticle> generated;
		try
		{
			generated = await RequestGeneratedArticlesAsync(request);
		}
		catch (Exception ex)
		{
			if (UseOpenRouterHeadlines)
			{
				_openRouterFailureReporter?.Invoke(ex);
			}
			_monitor.Log("WriteFactStoriesAsync: AI rewrite failed: " + ex.Message, (LogLevel)0);
			return stories;
		}
		for (int i = 0; i < stories.Count && i < generated.Count; i++)
		{
			string title = (generated[i].Title ?? string.Empty).Trim();
			string content = (generated[i].Content ?? string.Empty).Trim();
			string factText = $"{facts[i].Title} {facts[i].Content} {townProfile.CanonTown}";
			if (NewspaperFactCheck.IsGrounded(title, factText, _knownNames, checkCapitalizedWords: false) && NewspaperFactCheck.IsGrounded(content, factText, _knownNames, checkCapitalizedWords: true) && NewspaperFactCheck.KeepsNamesAndNumbers(title + " " + content, facts[i].Content, _knownNames))
			{
				stories[i] = BuildFactStory(state, title, content, facts[i].Category, facts[i].Kind);
				continue;
			}
			_monitor.Log($"Fact story rewrite rejected (adds or drops names, places or numbers): '{title}: {content}'; printing the fact as written.", (LogLevel)1);
		}
		return stories;
	}

	private async Task<NewspaperArticle?> WriteOpinionColumnAsync(SaveState state, NewspaperArticle? leadStory)
	{
		if (leadStory == null || !CanWriteNewspaperBodyWithAi)
		{
			return null;
		}
		TownProfile townProfile = _townProfile;
		GenerateArticlesRequest request = new GenerateArticlesRequest
		{
			ShortName = "Editor",
			Name = townProfile.NewspaperEditorName,
			CharacterDescription = "Writes a short, warm Editor's Corner opinion about one story from today's paper.",
			SystemPrompt = "Write a short opinion column for " + townProfile.CanonTown + "'s paper about the story given. It is opinion, not news: never add names, places, numbers or events. " + I18n.BuildPromptLanguageInstruction(),
			KeepGameState = true,
			Context = new ArticleGenerationContext
			{
				Season = state.Calendar.Season,
				Day = state.Calendar.Day,
				Year = state.Calendar.Year,
				OpinionOn = leadStory.Title + ": " + leadStory.Content,
				Count = 1
			}
		};
		List<NewspaperArticle> generated;
		try
		{
			generated = await RequestGeneratedArticlesAsync(request);
		}
		catch (Exception ex)
		{
			if (UseOpenRouterHeadlines)
			{
				_openRouterFailureReporter?.Invoke(ex);
			}
			_monitor.Log("WriteOpinionColumnAsync: AI column failed: " + ex.Message, (LogLevel)0);
			return null;
		}
		NewspaperArticle column = generated.FirstOrDefault();
		if (column == null)
		{
			return null;
		}
		string title = (column.Title ?? string.Empty).Trim();
		string content = (column.Content ?? string.Empty).Trim();
		string storyText = $"{leadStory.Title} {leadStory.Content} {townProfile.CanonTown}";
		if (string.Equals(title, leadStory.Title, StringComparison.OrdinalIgnoreCase) || !NewspaperFactCheck.IsGrounded(title, storyText, _knownNames, checkCapitalizedWords: false) || !NewspaperFactCheck.IsGrounded(content, storyText, _knownNames, checkCapitalizedWords: true))
		{
			_monitor.Log($"Opinion column rejected (adds names, places or numbers, or repeats the story): '{title}: {content}'.", (LogLevel)1);
			return null;
		}
		return new NewspaperArticle
		{
			Title = title,
			Content = content,
			Category = leadStory.Category,
			SourceNpc = townProfile.NewspaperEditorName,
			IsOpinion = true,
			Day = state.Calendar.Day,
			ExpirationDay = state.Calendar.Day + 1
		};
	}

	private NewspaperArticle BuildFactStory(SaveState state, string title, string content, string category, string kind)
	{
		return new NewspaperArticle
		{
			Title = title,
			Content = content,
			Category = category,
			StoryKind = kind,
			SourceNpc = _townProfile.NewspaperEditorName,
			Day = state.Calendar.Day,
			ExpirationDay = state.Calendar.Day + 2
		};
	}

	private async Task<string?> TryGenerateOpenRouterHeadlineAsync(string articleTitle, string articleCategory, string articleContent)
	{
		if (!UseOpenRouterHeadlines)
		{
			return null;
		}
		if (_openRouterHeadlineGate != null && _openRouterHeadlineGate())
		{
			_monitor.Log("OpenRouter headline skipped by provider quota gate; using fallback headline.", (LogLevel)0);
			return null;
		}
		OpenRouterClient openRouter = _openRouter;
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(150.0));
			string systemPrompt = "You are the editor of a small-town newspaper in a Stardew Valley town. Turn the given article into ONE sensational, punchy tabloid-style headline about the article's concrete event: who did what, or what happened. Every fact in it must come from the article: no names, places, numbers or events it does not contain. Keep the article's tense: never present a suggestion, wish, forecast or list as something that already happened. The headline must be 4 to 12 words and under 60 characters. NEVER answer with a status line, meta-label, or report header: no 'Something: safe/ok/clear/complete' forms, no bare category or section names as prefixes (Safety, Report, Weather, Market), no single all-caps word. Output ONLY the headline text on a single line, no quotes, no markdown, no commentary. " + I18n.BuildPromptLanguageInstruction();
			string userTurn = $"Article title: {articleTitle}\nCategory: {articleCategory}\nContent: {articleContent}";
			string first = await openRouter.ChatCompletionAsync(new List<(string, string)>
			{
				("system", systemPrompt),
				("user", userTurn)
			}, cts.Token);
			string headline = NormalizeOpenRouterHeadline(first);
			if (headline != null)
			{
				return headline;
			}
			_monitor.Log("OpenRouter headline rejected (empty, length, or meta-label); retrying once with corrective instruction.", (LogLevel)3);
			headline = NormalizeOpenRouterHeadline(await openRouter.ChatCompletionAsync(new List<(string, string)>
			{
				("system", systemPrompt),
				("user", userTurn),
				("assistant", (first ?? string.Empty).Trim()),
				("user", "That was rejected: it did not describe the article's event. Reply with ONE newspaper headline of 4 to 12 words stating the concrete event (who did what, or what happened). No labels, no status words, no category names as prefixes, no all-caps single words, no quotes, single line, under 60 characters.")
			}, cts.Token));
			if (headline != null)
			{
				return headline;
			}
			_monitor.Log("OpenRouter headline retry also rejected; using fallback headline.", (LogLevel)3);
			return null;
		}
		catch (Exception ex)
		{
			_openRouterFailureReporter?.Invoke(ex);
			_monitor.Log("OpenRouter headline failed: " + ex.Message, (LogLevel)3);
			return null;
		}
	}

	private string? NormalizeOpenRouterHeadline(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		string text = Player2Client.StripHeadlineMarkup(raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0]).Trim('"', '\'', '“', '”', '‘', '’').Trim();
		int num = (text.Any((char ch) => ch >= '⺀') ? 4 : 10);
		if (text.Length < num || text.Length > 60)
		{
			_monitor.Log($"OpenRouter headline rejected on length ({text.Length}): '{text}'.", (LogLevel)0);
			return null;
		}
		if (HeadlineMetaLabelPattern.IsMatch(text) || HeadlineAllCapsPattern.IsMatch(text))
		{
			_monitor.Log("OpenRouter headline rejected as meta-label: '" + text + "'.", (LogLevel)0);
			return null;
		}
		return text;
	}

	private async Task<string> SelectHeadlineAsync(List<NewspaperArticle> articles, SaveState state)
	{
		if (articles.Count == 0)
		{
			_monitor.Log("SelectHeadlineAsync: No articles, using fallback", (LogLevel)0);
			return BuildQuietDayHeadline(_townProfile);
		}
		NewspaperArticle leadArticle = articles.FirstOrDefault((NewspaperArticle a) => IsTownReporterSource(a.SourceNpc) && (a.Content.Contains("incident", StringComparison.OrdinalIgnoreCase) || a.Content.Contains("Rescue", StringComparison.OrdinalIgnoreCase) || a.Content.Contains("Storm", StringComparison.OrdinalIgnoreCase))) ?? articles.FirstOrDefault((NewspaperArticle a) => IsTownReporterSource(a.SourceNpc)) ?? articles.FirstOrDefault((NewspaperArticle a) => a.Category.Equals("market", StringComparison.OrdinalIgnoreCase) || a.Category.Equals("nature", StringComparison.OrdinalIgnoreCase)) ?? articles[0];
		_monitor.Log("SelectHeadlineAsync: Lead article: " + leadArticle.Title, (LogLevel)0);
		string headline = await TryGenerateOpenRouterHeadlineAsync(leadArticle.Title, leadArticle.Category, leadArticle.Content);
		if (headline == null && _player2 != null && !UseOpenRouterHeadlines)
		{
			headline = await _player2.TryGenerateSensationalHeadlineAsync(leadArticle.Title, leadArticle.Category, leadArticle.Content, default);
		}
		if (headline == null)
		{
			return FallbackHeadline(leadArticle.Title);
		}
		if (!NewspaperFactCheck.IsGrounded(headline, $"{leadArticle.Title} {leadArticle.Content} {_townProfile.CanonTown}", _knownNames, checkCapitalizedWords: false))
		{
			_monitor.Log("SelectHeadlineAsync: Headline rejected (adds names or numbers not in the article): " + headline, (LogLevel)1);
			return FallbackHeadline(leadArticle.Title);
		}
		_monitor.Log("SelectHeadlineAsync: Got headline: " + headline, (LogLevel)1);
		return headline;
	}

	public static string BuildFallbackSensationalTitle(string title)
	{
		string text = (title ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			text = "Town Buzz";
		}
		return FallbackHeadline(text);
	}

	private static string FallbackHeadline(string title)
	{
		string[] array = new string[4] { "BREAKING:", "SHOCKING:", "URGENT:", "ALERT:" };
		int num = Math.Abs(title.GetHashCode());
		string text = array[num % array.Length];
		string text2 = (string.IsNullOrWhiteSpace(title) ? "Town Buzz" : title.Trim());
		return text + " " + text2 + "!";
	}

	private static bool IsTownReporterSource(string sourceNpc)
	{
		if (string.IsNullOrWhiteSpace(sourceNpc))
		{
			return false;
		}
		return string.Equals(sourceNpc, "Town Reporter", StringComparison.OrdinalIgnoreCase) || string.Equals(sourceNpc, "Town Report", StringComparison.OrdinalIgnoreCase);
	}

	private static string Cap(string value)
	{
		return QuestTextHelper.GetLocalizedObjectDisplayName(value);
	}

	private static NewspaperMarketLine BuildMarketLine(string templateId, CropTrendEntry entry)
	{
		return new NewspaperMarketLine
		{
			TemplateId = templateId,
			CropKey = entry.Crop,
			PriceToday = entry.Today,
			DeltaPct = entry.DeltaPct
		};
	}

	private async Task<List<string>> GenerateDynamicMarketOutlookHintsAsync(SaveState state)
	{
		if (!CanWriteNewspaperBodyWithAi)
		{
			return new List<string>();
		}
		List<string> movers = (from x in (from kv in state.Economy.Crops
				where kv.Value.PriceYesterday > 0 && kv.Value.PriceToday != kv.Value.PriceYesterday
				select new
				{
					Crop = kv.Key,
					Entry = kv.Value,
					DeltaPct = (float)(kv.Value.PriceToday - kv.Value.PriceYesterday) / (float)kv.Value.PriceYesterday
				} into x
				orderby Math.Abs(x.DeltaPct) descending
				select x).Take(6)
			select $"{Cap(x.Crop)} {x.Entry.PriceYesterday}g->{x.Entry.PriceToday}g ({x.DeltaPct * 100f:+0.#;-0.#;0}%)").ToList();
		KeyValuePair<string, CropEconomyEntry> scarcity = (from kv in state.Economy.Crops
			where kv.Value.ScarcityBonus > 0f
			orderby kv.Value.ScarcityBonus descending
			select kv).FirstOrDefault();
		string scarcityLead = (string.IsNullOrWhiteSpace(scarcity.Key) ? "none" : $"{Cap(scarcity.Key)} scarcity +{scarcity.Value.ScarcityBonus:P0}");
		List<string> activeEvents = (from ev in (from ev in state.Economy.MarketEvents
				where state.Calendar.Day >= ev.StartDay && state.Calendar.Day <= ev.EndDay
				orderby Math.Abs(ev.DeltaPct) descending
				select ev).Take(4)
			select $"{Cap(ev.Crop)} {ev.DeltaPct * 100f:+0.#;-0.#;0}% ({ev.Type})").ToList();
		GenerateMarketOutlookRequest request = new GenerateMarketOutlookRequest
		{
			Context = new MarketOutlookContext
			{
				Season = state.Calendar.Season,
				Day = state.Calendar.Day,
				Year = state.Calendar.Year,
				Mode = state.Config.Mode,
				Count = 2,
				MarketMovers = movers,
				ScarcityLead = scarcityLead,
				ActiveEvents = activeEvents
			}
		};
		List<string> hints = await RequestMarketOutlookHintsAsync(request);
		if (hints.Count == 0)
		{
			return hints;
		}
		string signals = $"{string.Join("; ", movers)} {scarcityLead} {string.Join("; ", activeEvents)} {state.Calendar.Season} {_townProfile.CanonTown}";
		List<string> cropNames = state.Economy.Crops.Keys.Select(Cap).ToList();
		List<string> signalCropNames = cropNames.Where((string name) => signals.Contains(name, StringComparison.OrdinalIgnoreCase)).ToList();
		List<string> namesToCheck = _knownNames.Concat(cropNames).ToList();
		return (from h in hints
			where !string.IsNullOrWhiteSpace(h)
			select h.Trim()).Where((string h) =>
		{
			if (NewspaperFactCheck.IsGrounded(h, signals, namesToCheck, checkCapitalizedWords: true) && signalCropNames.Any((string name) => h.Contains(name, StringComparison.OrdinalIgnoreCase)))
			{
				return true;
			}
			_monitor.Log("Market outlook line rejected (not in the market signals): " + h, (LogLevel)1);
			return false;
		}).Distinct(StringComparer.OrdinalIgnoreCase).Take(2)
			.ToList();
	}

	private static List<NewspaperMarketLine> BuildPressTimeMarketOutlookFallback(SaveState state)
	{
		List<NewspaperMarketLine> list = (from x in (from kv in state.Economy.Crops
				where kv.Value.PriceYesterday > 0 && kv.Value.PriceToday != kv.Value.PriceYesterday
				select new
				{
					Crop = kv.Key,
					Entry = kv.Value,
					DeltaPct = (float)(kv.Value.PriceToday - kv.Value.PriceYesterday) / (float)kv.Value.PriceYesterday
				} into x
				orderby Math.Abs(x.DeltaPct) descending
				select x).Take(2)
			select new NewspaperMarketLine
			{
				TemplateId = "press_time",
				CropKey = x.Crop,
				PriceToday = x.Entry.PriceToday,
				DeltaPct = x.DeltaPct
			}).ToList();
		if (list.Count == 0)
		{
			list.Add(new NewspaperMarketLine
			{
				TemplateId = "press_time_steady"
			});
		}
		return list;
	}

	private static CropTrendEntry? GetTopDown(SaveState state)
	{
		if (state.Economy.Crops.Count == 0)
		{
			return null;
		}
		return (from kv in state.Economy.Crops
			where kv.Value.PriceYesterday > 0 && kv.Value.PriceToday < kv.Value.PriceYesterday
			orderby (float)(kv.Value.PriceYesterday - kv.Value.PriceToday) / (float)kv.Value.PriceYesterday descending
			select new CropTrendEntry
			{
				Crop = kv.Key,
				Today = kv.Value.PriceToday,
				DeltaPct = (float)(kv.Value.PriceToday - kv.Value.PriceYesterday) / (float)kv.Value.PriceYesterday
			}).FirstOrDefault();
	}

	private static CropTrendEntry? GetTopUp(SaveState state)
	{
		if (state.Economy.Crops.Count == 0)
		{
			return null;
		}
		return (from kv in state.Economy.Crops
			where kv.Value.PriceYesterday > 0 && kv.Value.PriceToday > kv.Value.PriceYesterday
			orderby (float)(kv.Value.PriceToday - kv.Value.PriceYesterday) / (float)kv.Value.PriceYesterday descending
			select new CropTrendEntry
			{
				Crop = kv.Key,
				Today = kv.Value.PriceToday,
				DeltaPct = (float)(kv.Value.PriceToday - kv.Value.PriceYesterday) / (float)kv.Value.PriceYesterday
			}).FirstOrDefault();
	}
}
