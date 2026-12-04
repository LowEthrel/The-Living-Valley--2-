using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class NpcTranscriptArchiveService
{
	private sealed class TranscriptQueryResult
	{
		public string ExchangeId { get; init; } = string.Empty;

		public int Day { get; init; }

		public int Score { get; init; }

		public string Snippet { get; init; } = string.Empty;
	}

	private const int HotRawDays = 14;

	private const int MinHotRawExchanges = 120;

	private const int ChunkTargetSize = 24;

	private const int MaxCandidateChunksToDecompress = 2;

	private const int PerNpcCompressedPayloadCapBytes = 524288;

	private const int PerNpcPayloadExchangeCap = 1000;

	private const int GlobalCompressedPayloadCapBytes = 8388608;

	private static readonly string[] SecretPhrases = new string[7] { "secret", "between us", "don't tell", "dont tell", "keep this private", "keep it private", "confidential" };

	private static readonly string[] PromisePhrases = new string[9] { "promise", "promised", "i will", "i'll", "ill", "count on me", "deal", "agreed", "swore" };

	private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.General);

	private readonly Dictionary<string, Dictionary<string, HashSet<string>>> _rawKeywordPostingsByNpc = new Dictionary<string, Dictionary<string, HashSet<string>>>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, Dictionary<string, HashSet<string>>> _chunkKeywordPostingsByNpc = new Dictionary<string, Dictionary<string, HashSet<string>>>(StringComparer.OrdinalIgnoreCase);

	public string BeginPendingExchange(SaveState state, string npcName, string npcDisplayName, string playerText, int day, int timeOfDay, string season, int year, string locationName, string contextTag)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return string.Empty;
		}
		NpcTranscriptArchive archive = GetArchive(state, npcName);
		string text = Guid.NewGuid().ToString("N");
		archive.PendingExchanges.Add(new PendingTranscriptExchange
		{
			ExchangeId = Guid.NewGuid().ToString("N"),
			RequestToken = text,
			NpcId = npcName.Trim(),
			NpcDisplayName = (string.IsNullOrWhiteSpace(npcDisplayName) ? npcName.Trim() : npcDisplayName.Trim()),
			Day = day,
			TimeOfDay = timeOfDay,
			Season = (string.IsNullOrWhiteSpace(season) ? "spring" : season.Trim()),
			Year = Math.Max(1, year),
			LocationName = (locationName ?? string.Empty).Trim(),
			ContextTag = (string.IsNullOrWhiteSpace(contextTag) ? "player_chat" : contextTag.Trim()),
			PlayerText = (playerText ?? string.Empty).Trim(),
			Visibility = ComputeVisibility(playerText),
			SourceRefKind = "chat",
			SourceRefId = text
		});
		archive.LastUpdatedDay = day;
		return text;
	}

	public TranscriptExchange? CompletePendingExchange(SaveState state, string npcName, string npcText, int day, string completionState = "complete")
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return null;
		}
		NpcTranscriptArchive archive = GetArchive(state, npcName);
		if (archive.PendingExchanges.Count == 0)
		{
			return null;
		}
		PendingTranscriptExchange pendingTranscriptExchange = archive.PendingExchanges[0];
		archive.PendingExchanges.RemoveAt(0);
		string text = (pendingTranscriptExchange.PlayerText + " " + npcText).Trim();
		TranscriptExchange transcriptExchange = new TranscriptExchange
		{
			ExchangeId = pendingTranscriptExchange.ExchangeId,
			RequestToken = pendingTranscriptExchange.RequestToken,
			NpcId = pendingTranscriptExchange.NpcId,
			NpcDisplayName = pendingTranscriptExchange.NpcDisplayName,
			Day = pendingTranscriptExchange.Day,
			TimeOfDay = pendingTranscriptExchange.TimeOfDay,
			Season = pendingTranscriptExchange.Season,
			Year = pendingTranscriptExchange.Year,
			LocationName = pendingTranscriptExchange.LocationName,
			ContextTag = pendingTranscriptExchange.ContextTag,
			PlayerText = pendingTranscriptExchange.PlayerText,
			NpcText = (npcText ?? string.Empty).Trim(),
			Keywords = ExtractKeywords(text),
			Importance = ComputeImportance(text, pendingTranscriptExchange.ContextTag),
			Visibility = NormalizeVisibility(pendingTranscriptExchange.Visibility, text),
			CompletionState = NormalizeCompletionState(completionState),
			SourceRefKind = pendingTranscriptExchange.SourceRefKind,
			SourceRefId = pendingTranscriptExchange.SourceRefId,
			LinkedImportantMemoryIds = new List<string>()
		};
		archive.RawExchanges.Add(transcriptExchange);
		archive.LastUpdatedDay = Math.Max(day, pendingTranscriptExchange.Day);
		IndexRawExchange(transcriptExchange);
		return transcriptExchange;
	}

	public int FinalizePendingExchanges(SaveState state, int day)
	{
		int num = 0;
		foreach (NpcTranscriptArchive value in state.TranscriptArchive.Archives.Values)
		{
			while (value.PendingExchanges.Count > 0)
			{
				PendingTranscriptExchange pendingTranscriptExchange = value.PendingExchanges[0];
				value.PendingExchanges.RemoveAt(0);
				value.RawExchanges.Add(new TranscriptExchange
				{
					ExchangeId = pendingTranscriptExchange.ExchangeId,
					RequestToken = pendingTranscriptExchange.RequestToken,
					NpcId = pendingTranscriptExchange.NpcId,
					NpcDisplayName = pendingTranscriptExchange.NpcDisplayName,
					Day = pendingTranscriptExchange.Day,
					TimeOfDay = pendingTranscriptExchange.TimeOfDay,
					Season = pendingTranscriptExchange.Season,
					Year = pendingTranscriptExchange.Year,
					LocationName = pendingTranscriptExchange.LocationName,
					ContextTag = pendingTranscriptExchange.ContextTag,
					PlayerText = pendingTranscriptExchange.PlayerText,
					NpcText = string.Empty,
					Keywords = ExtractKeywords(pendingTranscriptExchange.PlayerText),
					Importance = ComputeImportance(pendingTranscriptExchange.PlayerText, pendingTranscriptExchange.ContextTag),
					Visibility = pendingTranscriptExchange.Visibility,
					CompletionState = "timed_out",
					SourceRefKind = pendingTranscriptExchange.SourceRefKind,
					SourceRefId = pendingTranscriptExchange.SourceRefId,
					LinkedImportantMemoryIds = new List<string>()
				});
				value.LastUpdatedDay = Math.Max(value.LastUpdatedDay, day);
				num++;
			}
		}
		if (num > 0)
		{
			RebuildTransientIndexes(state);
		}
		return num;
	}

	public bool HasTranscriptHistory(SaveState state, string npcName)
	{
		NpcTranscriptArchive value;
		return !string.IsNullOrWhiteSpace(npcName) && state.TranscriptArchive.Archives.TryGetValue(npcName, out value) && ((value.RawExchanges?.Count ?? 0) > 0 || (value.Chunks?.Count ?? 0) > 0);
	}

	public bool TryBuildGreetingCue(SaveState state, string npcName, out string greeting)
	{
		greeting = string.Empty;
		if (!state.TranscriptArchive.Archives.TryGetValue(npcName, out NpcTranscriptArchive value))
		{
			return false;
		}
		TranscriptExchange transcriptExchange = (from exchange in value.RawExchanges
			where !string.IsNullOrWhiteSpace(exchange.PlayerText) || !string.IsNullOrWhiteSpace(exchange.NpcText)
			orderby exchange.Day descending, exchange.TimeOfDay descending
			select exchange).FirstOrDefault();
		if (transcriptExchange != null)
		{
			string text = transcriptExchange.Keywords.FirstOrDefault((string keyword) => keyword.Length >= 4);
			greeting = (string.IsNullOrWhiteSpace(text) ? "I still remember our last conversation." : ("I still remember our last talk about " + text + "."));
			return true;
		}
		if (!value.Chunks.Any((TranscriptChunkHeader chunk) => !string.IsNullOrWhiteSpace(chunk.Summary)))
		{
			return false;
		}
		greeting = "I still remember the shape of our earlier conversations.";
		return true;
	}

	public bool TryBuildGroundedReply(SaveState state, string npcName, out string reply)
	{
		reply = string.Empty;
		if (!state.TranscriptArchive.Archives.TryGetValue(npcName, out NpcTranscriptArchive value))
		{
			return false;
		}
		TranscriptExchange transcriptExchange = (from exchange in value.RawExchanges
			where !string.IsNullOrWhiteSpace(exchange.NpcText)
			orderby exchange.Day descending, exchange.TimeOfDay descending
			select exchange).FirstOrDefault();
		if (transcriptExchange != null)
		{
			reply = "Last time we left off here: " + BuildReplySnippet(transcriptExchange);
			return true;
		}
		TranscriptChunkHeader transcriptChunkHeader = value.Chunks.OrderByDescending((TranscriptChunkHeader chunk) => chunk.DayRangeEnd).FirstOrDefault((TranscriptChunkHeader chunk) => !string.IsNullOrWhiteSpace(chunk.Summary));
		if (transcriptChunkHeader == null)
		{
			return false;
		}
		reply = "We've talked about this before: " + EnsureSentenceTerminal(TrimForPrompt(transcriptChunkHeader.Summary, 96));
		return true;
	}

	public string BuildTranscriptRecallBlock(SaveState state, string npcName, string playerText, int day, int topK = 3, int charCap = 420)
	{
		List<TranscriptQueryResult> list = QueryRelevantTranscriptSnippets(state, npcName, playerText, day, topK);
		if (list.Count == 0)
		{
			return string.Empty;
		}
		IEnumerable<string> parts = list.Select((TranscriptQueryResult result) => $"Day {result.Day}: {result.Snippet}");
		return JoinWithinCap("NPC_TRANSCRIPT_RECALL[" + npcName + "]: ", parts, charCap);
	}

	public void RollWarmChunks(SaveState state, int currentDay)
	{
		bool flag = false;
		foreach (NpcTranscriptArchive value in state.TranscriptArchive.Archives.Values)
		{
			List<TranscriptExchange> list = (from exchange in value.RawExchanges
				orderby exchange.Day, exchange.TimeOfDay
				select exchange).ToList();
			if (list.Count <= 24)
			{
				continue;
			}
			int val = Math.Max(0, list.Count - 120);
			int hotCutoffDay = currentDay - 14;
			int num = list.FindIndex((TranscriptExchange exchange) => exchange.Day >= hotCutoffDay);
			if (num < 0)
			{
				num = list.Count;
			}
			int num2 = Math.Min(val, num);
			if (num2 < 24)
			{
				continue;
			}
			List<TranscriptExchange> list2 = list.Take(num2).ToList();
			if (list2.Count < 24)
			{
				continue;
			}
			foreach (IEnumerable<TranscriptExchange> item in Batch(list2, 24))
			{
				List<TranscriptExchange> list3 = item.ToList();
				if (list3.Count != 0)
				{
					value.Chunks.Add(BuildChunkHeader(list3));
					flag = true;
				}
			}
			value.RawExchanges = list.Skip(num2).ToList();
		}
		if (flag)
		{
			RebuildTransientIndexes(state);
		}
	}

	public void PruneArchiveIfNeeded(SaveState state)
	{
		foreach (NpcTranscriptArchive value in state.TranscriptArchive.Archives.Values)
		{
			PruneNpcArchive(value);
		}
		int num = ((IEnumerable<NpcTranscriptArchive>)state.TranscriptArchive.Archives.Values).Sum((Func<NpcTranscriptArchive, int>)GetPayloadBytes);
		if (num <= 8388608)
		{
			return;
		}
		foreach (TranscriptChunkHeader item in from chunk in state.TranscriptArchive.Archives.Values.SelectMany((NpcTranscriptArchive archive) => archive.Chunks)
			where !string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64)
			orderby chunk.DayRangeEnd, chunk.DayRangeStart
			select chunk)
		{
			item.CompressionCodec = "summary_only";
			item.CompressedPayloadBase64 = string.Empty;
			num = ((IEnumerable<NpcTranscriptArchive>)state.TranscriptArchive.Archives.Values).Sum((Func<NpcTranscriptArchive, int>)GetPayloadBytes);
			if (num <= 8388608)
			{
				break;
			}
		}
	}

	public void RebuildTransientIndexes(SaveState state)
	{
		_rawKeywordPostingsByNpc.Clear();
		_chunkKeywordPostingsByNpc.Clear();
		foreach (var (npcNameOverride, npcTranscriptArchive2) in state.TranscriptArchive.Archives)
		{
			IEnumerable<TranscriptExchange> rawExchanges = npcTranscriptArchive2.RawExchanges;
			foreach (TranscriptExchange item in rawExchanges ?? Enumerable.Empty<TranscriptExchange>())
			{
				IndexRawExchange(item, npcNameOverride);
			}
			IEnumerable<TranscriptChunkHeader> chunks = npcTranscriptArchive2.Chunks;
			foreach (TranscriptChunkHeader item2 in chunks ?? Enumerable.Empty<TranscriptChunkHeader>())
			{
				IndexChunk(item2, npcNameOverride);
			}
		}
	}

	public string DescribeArchive(SaveState state, string npcName)
	{
		if (!state.TranscriptArchive.Archives.TryGetValue(npcName, out NpcTranscriptArchive value))
		{
			return "Transcript archive " + npcName + ": raw=0, chunks=0, payload_chunks=0, pending=0";
		}
		int value2 = Enumerable.Count(value.Chunks, (TranscriptChunkHeader chunk) => !string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64));
		List<int> list = value.RawExchanges.Select((TranscriptExchange exchange) => exchange.Day).Concat(value.Chunks.SelectMany((TranscriptChunkHeader chunk) => new int[2] { chunk.DayRangeStart, chunk.DayRangeEnd })).ToList();
		int value3 = ((list.Count != 0) ? list.Min() : 0);
		int value4 = ((list.Count != 0) ? list.Max() : 0);
		return $"Transcript archive {npcName}: raw={value.RawExchanges.Count}, chunks={value.Chunks.Count}, payload_chunks={value2}, pending={value.PendingExchanges.Count}, oldest_day={value3}, newest_day={value4}";
	}

	private List<TranscriptQueryResult> QueryRelevantTranscriptSnippets(SaveState state, string npcName, string playerText, int day, int topK)
	{
		if (string.IsNullOrWhiteSpace(npcName) || !state.TranscriptArchive.Archives.TryGetValue(npcName, out NpcTranscriptArchive value))
		{
			return new List<TranscriptQueryResult>();
		}
		HashSet<string> queryTokens = ExtractKeywords(playerText).ToHashSet(StringComparer.OrdinalIgnoreCase);
		string promptLower = (playerText ?? string.Empty).Trim().ToLowerInvariant();
		List<TranscriptQueryResult> list = new List<TranscriptQueryResult>();
		foreach (TranscriptExchange item in SelectCandidateRawExchanges(value, npcName, queryTokens))
		{
			int num = ScoreExchange(item, queryTokens, promptLower, day);
			if (num > 0)
			{
				list.Add(new TranscriptQueryResult
				{
					ExchangeId = item.ExchangeId,
					Day = item.Day,
					Score = num,
					Snippet = BuildPromptSnippet(item)
				});
			}
		}
		foreach (TranscriptChunkHeader item2 in SelectCandidateChunks(value, npcName, queryTokens))
		{
			if (string.IsNullOrWhiteSpace(item2.CompressedPayloadBase64))
			{
				int num2 = ScoreChunkSummary(item2, queryTokens, promptLower, day);
				if (num2 > 0)
				{
					list.Add(new TranscriptQueryResult
					{
						ExchangeId = item2.ChunkId,
						Day = item2.DayRangeEnd,
						Score = num2,
						Snippet = EnsureSentenceTerminal(TrimForPrompt(item2.Summary, 130))
					});
				}
				continue;
			}
			foreach (TranscriptExchange item3 in from exchange in RestoreChunkExchanges(item2)
				orderby exchange.Day descending, exchange.TimeOfDay descending
				select exchange)
			{
				int num3 = ScoreExchange(item3, queryTokens, promptLower, day);
				if (num3 > 0)
				{
					list.Add(new TranscriptQueryResult
					{
						ExchangeId = item3.ExchangeId,
						Day = item3.Day,
						Score = num3,
						Snippet = BuildPromptSnippet(item3)
					});
				}
			}
		}
		return (from @group in (from result in list
				orderby result.Score descending, result.Day descending
				select result).GroupBy((TranscriptQueryResult result) => result.ExchangeId, StringComparer.OrdinalIgnoreCase)
			select @group.First()).Take(topK).ToList();
	}

	private void IndexRawExchange(TranscriptExchange exchange, string? npcNameOverride = null)
	{
		string text = (string.IsNullOrWhiteSpace(npcNameOverride) ? exchange.NpcId : npcNameOverride);
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		Dictionary<string, HashSet<string>> orCreatePostings = GetOrCreatePostings(_rawKeywordPostingsByNpc, text);
		string[] array = exchange.Keywords ?? Array.Empty<string>();
		foreach (string text2 in array)
		{
			if (!string.IsNullOrWhiteSpace(text2))
			{
				if (!orCreatePostings.TryGetValue(text2, out var value))
				{
					value = (orCreatePostings[text2] = new HashSet<string>(StringComparer.OrdinalIgnoreCase));
				}
				value.Add(exchange.ExchangeId);
			}
		}
	}

	private void IndexChunk(TranscriptChunkHeader chunk, string? npcNameOverride = null)
	{
		string text = (string.IsNullOrWhiteSpace(npcNameOverride) ? chunk.NpcId : npcNameOverride);
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		Dictionary<string, HashSet<string>> orCreatePostings = GetOrCreatePostings(_chunkKeywordPostingsByNpc, text);
		string[] array = chunk.TopKeywords ?? Array.Empty<string>();
		foreach (string text2 in array)
		{
			if (!string.IsNullOrWhiteSpace(text2))
			{
				if (!orCreatePostings.TryGetValue(text2, out var value))
				{
					value = (orCreatePostings[text2] = new HashSet<string>(StringComparer.OrdinalIgnoreCase));
				}
				value.Add(chunk.ChunkId);
			}
		}
	}

	private static NpcTranscriptArchive GetArchive(SaveState state, string npcName)
	{
		if (!state.TranscriptArchive.Archives.TryGetValue(npcName, out NpcTranscriptArchive value))
		{
			string text = state.TranscriptArchive.Archives.Keys.FirstOrDefault((string key) => string.Equals(key, npcName, StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrWhiteSpace(text) && state.TranscriptArchive.Archives.TryGetValue(text, out value))
			{
				return value;
			}
			value = new NpcTranscriptArchive();
			state.TranscriptArchive.Archives[npcName] = value;
		}
		return value;
	}

	private IEnumerable<TranscriptExchange> SelectCandidateRawExchanges(NpcTranscriptArchive archive, string npcName, HashSet<string> queryTokens)
	{
		if (archive.RawExchanges.Count == 0)
		{
			return Enumerable.Empty<TranscriptExchange>();
		}
		if (queryTokens.Count == 0 || !_rawKeywordPostingsByNpc.TryGetValue(npcName, out Dictionary<string, HashSet<string>> value))
		{
			return archive.RawExchanges.TakeLast(12);
		}
		HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string queryToken in queryTokens)
		{
			if (value.TryGetValue(queryToken, out var value2))
			{
				ids.UnionWith(value2);
			}
		}
		return (ids.Count == 0) ? archive.RawExchanges.TakeLast(12) : archive.RawExchanges.Where((TranscriptExchange exchange) => ids.Contains(exchange.ExchangeId)).TakeLast(24);
	}

	private IEnumerable<TranscriptChunkHeader> SelectCandidateChunks(NpcTranscriptArchive archive, string npcName, HashSet<string> queryTokens)
	{
		if (archive.Chunks.Count == 0)
		{
			return Enumerable.Empty<TranscriptChunkHeader>();
		}
		if (queryTokens.Count == 0 || !_chunkKeywordPostingsByNpc.TryGetValue(npcName, out Dictionary<string, HashSet<string>> value))
		{
			return archive.Chunks.OrderByDescending((TranscriptChunkHeader chunk) => chunk.DayRangeEnd).Take(2);
		}
		HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string queryToken in queryTokens)
		{
			if (value.TryGetValue(queryToken, out var value2))
			{
				ids.UnionWith(value2);
			}
		}
		List<TranscriptChunkHeader> list = (from chunk in archive.Chunks
			where ids.Count == 0 || ids.Contains(chunk.ChunkId)
			orderby CountOverlap(chunk.TopKeywords, queryTokens) descending, chunk.DayRangeEnd descending
			select chunk).Take(2).ToList();
		IEnumerable<TranscriptChunkHeader> result;
		if (list.Count != 0)
		{
			IEnumerable<TranscriptChunkHeader> enumerable = list;
			result = enumerable;
		}
		else
		{
			result = archive.Chunks.OrderByDescending((TranscriptChunkHeader chunk) => chunk.DayRangeEnd).Take(2);
		}
		return result;
	}

	private void PruneNpcArchive(NpcTranscriptArchive archive)
	{
		int payloadBytes = GetPayloadBytes(archive);
		int num = archive.RawExchanges.Count + archive.Chunks.Where((TranscriptChunkHeader chunk) => !string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64)).Sum((TranscriptChunkHeader chunk) => chunk.ExchangeCount);
		if (payloadBytes <= 524288 && num <= 1000)
		{
			return;
		}
		foreach (TranscriptChunkHeader item in from chunk in archive.Chunks
			where !string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64)
			orderby chunk.DayRangeEnd, chunk.DayRangeStart
			select chunk)
		{
			item.CompressionCodec = "summary_only";
			item.CompressedPayloadBase64 = string.Empty;
			payloadBytes = GetPayloadBytes(archive);
			num = archive.RawExchanges.Count + archive.Chunks.Where((TranscriptChunkHeader c) => !string.IsNullOrWhiteSpace(c.CompressedPayloadBase64)).Sum((TranscriptChunkHeader c) => c.ExchangeCount);
			if (payloadBytes <= 524288 && num <= 1000)
			{
				break;
			}
		}
	}

	private TranscriptChunkHeader BuildChunkHeader(List<TranscriptExchange> exchanges)
	{
		string text = JsonSerializer.Serialize(exchanges, _jsonOptions);
		string[] topKeywords = (from @group in (from @group in (from keyword in exchanges.SelectMany((TranscriptExchange exchange) => exchange.Keywords ?? Array.Empty<string>())
					where !string.IsNullOrWhiteSpace(keyword)
					select keyword).GroupBy((string keyword) => keyword, StringComparer.OrdinalIgnoreCase)
				orderby @group.Count() descending
				select @group).ThenBy((IGrouping<string, string> @group) => @group.Key, StringComparer.OrdinalIgnoreCase).Take(18)
			select @group.Key).ToArray();
		return new TranscriptChunkHeader
		{
			ChunkId = Guid.NewGuid().ToString("N"),
			NpcId = exchanges[0].NpcId,
			DayRangeStart = exchanges.Min((TranscriptExchange exchange) => exchange.Day),
			DayRangeEnd = exchanges.Max((TranscriptExchange exchange) => exchange.Day),
			ExchangeCount = exchanges.Count,
			Summary = BuildChunkSummary(exchanges),
			TopKeywords = topKeywords,
			ImportanceMax = exchanges.Max((TranscriptExchange exchange) => exchange.Importance),
			CompressionCodec = "gzip",
			CompressedPayloadBase64 = CompressToBase64(text)
		};
	}

	private static string BuildChunkSummary(List<TranscriptExchange> exchanges)
	{
		TranscriptExchange transcriptExchange = (from exchange in exchanges
			orderby exchange.Importance descending, exchange.Day descending
			select exchange).FirstOrDefault();
		if (transcriptExchange == null)
		{
			return string.Empty;
		}
		if (!string.IsNullOrWhiteSpace(transcriptExchange.PlayerText) && !string.IsNullOrWhiteSpace(transcriptExchange.NpcText))
		{
			return $"Player said '{TrimForPrompt(transcriptExchange.PlayerText, 50)}' and {transcriptExchange.NpcDisplayName} replied '{TrimForPrompt(transcriptExchange.NpcText, 50)}'.";
		}
		return (!string.IsNullOrWhiteSpace(transcriptExchange.PlayerText)) ? ("Player said '" + TrimForPrompt(transcriptExchange.PlayerText, 90) + "'.") : (transcriptExchange.NpcDisplayName + " said '" + TrimForPrompt(transcriptExchange.NpcText, 90) + "'.");
	}

	private static Dictionary<string, HashSet<string>> GetOrCreatePostings(Dictionary<string, Dictionary<string, HashSet<string>>> postingsByNpc, string npcName)
	{
		if (!postingsByNpc.TryGetValue(npcName, out Dictionary<string, HashSet<string>> value))
		{
			value = (postingsByNpc[npcName] = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase));
		}
		return value;
	}

	private static IEnumerable<IEnumerable<T>> Batch<T>(IEnumerable<T> source, int size)
	{
		List<T> batch = new List<T>(size);
		foreach (T item in source)
		{
			batch.Add(item);
			if (batch.Count >= size)
			{
				yield return batch;
				batch = new List<T>(size);
			}
		}
		if (batch.Count > 0)
		{
			yield return batch;
		}
	}

	private static IEnumerable<TranscriptExchange> RestoreChunkExchanges(TranscriptChunkHeader chunk)
	{
		if (string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64))
		{
			return Enumerable.Empty<TranscriptExchange>();
		}
		try
		{
			string json = DecompressFromBase64(chunk.CompressedPayloadBase64);
			IEnumerable<TranscriptExchange> enumerable = JsonSerializer.Deserialize<List<TranscriptExchange>>(json);
			return enumerable ?? Enumerable.Empty<TranscriptExchange>();
		}
		catch
		{
			return Enumerable.Empty<TranscriptExchange>();
		}
	}

	private static string CompressToBase64(string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		using MemoryStream memoryStream = new MemoryStream();
		using (GZipStream gZipStream = new GZipStream(memoryStream, CompressionLevel.SmallestSize, leaveOpen: true))
		{
			gZipStream.Write(bytes, 0, bytes.Length);
		}
		return Convert.ToBase64String(memoryStream.ToArray());
	}

	private static string DecompressFromBase64(string base64)
	{
		byte[] buffer = Convert.FromBase64String(base64);
		using MemoryStream stream = new MemoryStream(buffer);
		using GZipStream gZipStream = new GZipStream(stream, CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		gZipStream.CopyTo(memoryStream);
		return Encoding.UTF8.GetString(memoryStream.ToArray());
	}

	private static string[] ExtractKeywords(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return Array.Empty<string>();
		}
		List<string> list = new List<string>();
		foreach (Match item in Regex.Matches(text.ToLowerInvariant(), "[\\p{L}\\p{N}][\\p{L}\\p{N}_'-]{2,}", RegexOptions.CultureInvariant))
		{
			string text2 = item.Value.Trim('\'', '"', '.', ',', '!', '?', ';', ':');
			if (text2.Length >= 3)
			{
				list.Add(text2);
			}
		}
		foreach (string item2 in SecretPhrases.Concat(PromisePhrases).Concat(new string[2] { "last time", "you said" }))
		{
			if (text.Contains(item2, StringComparison.OrdinalIgnoreCase))
			{
				list.Add(item2);
			}
		}
		if (list.Count < 3)
		{
			list.AddRange(BuildCharacterNGrams(text, 3, 12));
		}
		return list.Where((string keyword) => !string.IsNullOrWhiteSpace(keyword)).Distinct(StringComparer.OrdinalIgnoreCase).Take(24)
			.ToArray();
	}

	private static int ComputeImportance(string? text, string? contextTag)
	{
		string text2 = (text ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text2))
		{
			return 1;
		}
		int num = 1;
		if (ContainsAny(text2, SecretPhrases))
		{
			num = Math.Max(num, 5);
		}
		if (ContainsAny(text2, PromisePhrases))
		{
			num = Math.Max(num, 4);
		}
		if (text2.Contains("favorite", StringComparison.OrdinalIgnoreCase) || text2.Contains("prefer", StringComparison.OrdinalIgnoreCase) || text2.Contains("like", StringComparison.OrdinalIgnoreCase))
		{
			num = Math.Max(num, 3);
		}
		if (!string.IsNullOrWhiteSpace(contextTag) && contextTag.Contains("quest", StringComparison.OrdinalIgnoreCase))
		{
			num = Math.Max(num, 4);
		}
		return Math.Clamp(num, 1, 5);
	}

	private static string ComputeVisibility(string? text)
	{
		return ContainsAny(text ?? string.Empty, SecretPhrases) ? "private" : "npc_only";
	}

	private static string NormalizeVisibility(string visibility, string text)
	{
		if (string.Equals(visibility, "private", StringComparison.OrdinalIgnoreCase))
		{
			return "private";
		}
		if (string.Equals(visibility, "shareable", StringComparison.OrdinalIgnoreCase))
		{
			return "shareable";
		}
		return ComputeVisibility(text);
	}

	private static string NormalizeCompletionState(string? completionState)
	{
		string text = (completionState ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"fallback_completed" => "fallback_completed", 
			"player_only" => "player_only", 
			"timed_out" => "timed_out", 
			_ => "complete", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string BuildReplySnippet(TranscriptExchange exchange)
	{
		if (!string.IsNullOrWhiteSpace(exchange.NpcText))
		{
			return EnsureSentenceTerminal(TrimForPrompt(exchange.NpcText, 96));
		}
		if (!string.IsNullOrWhiteSpace(exchange.PlayerText))
		{
			return EnsureSentenceTerminal(TrimForPrompt(exchange.PlayerText, 96));
		}
		return "we were talking before.";
	}

	private static string JoinWithinCap(string prefix, IEnumerable<string> parts, int charCap)
	{
		StringBuilder stringBuilder = new StringBuilder(prefix ?? string.Empty);
		int length = stringBuilder.Length;
		foreach (string item in parts.Where((string part) => !string.IsNullOrWhiteSpace(part)))
		{
			string text = ((stringBuilder.Length == length) ? string.Empty : " ");
			if (stringBuilder.Length + text.Length + item.Length > charCap)
			{
				break;
			}
			stringBuilder.Append(text);
			stringBuilder.Append(item);
		}
		return (stringBuilder.Length == length) ? string.Empty : stringBuilder.ToString();
	}

	private static string TrimForPrompt(string? text, int max)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		string text2 = Regex.Replace(text.Trim(), "\\s+", " ", RegexOptions.CultureInvariant);
		return (text2.Length > max) ? (text2.Substring(0, max) + "...") : text2;
	}

	private static string EnsureSentenceTerminal(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		return (text.EndsWith(".", StringComparison.Ordinal) || text.EndsWith("!", StringComparison.Ordinal) || text.EndsWith("?", StringComparison.Ordinal)) ? text : (text + ".");
	}

	private static int ScoreExchange(TranscriptExchange exchange, HashSet<string> queryTokens, string promptLower, int day)
	{
		int num = Math.Max(0, day - exchange.Day);
		int num2 = exchange.Importance * 10 + Math.Max(0, 28 - num);
		num2 += CountOverlap(exchange.Keywords, queryTokens) * 8;
		if (promptLower.Contains("remember", StringComparison.Ordinal))
		{
			num2 += 4;
		}
		if (ContainsAny(promptLower, PromisePhrases) && ContainsAny(exchange.PlayerText + " " + exchange.NpcText, PromisePhrases))
		{
			num2 += 14;
		}
		if (ContainsAny(promptLower, SecretPhrases) && ContainsAny(exchange.PlayerText + " " + exchange.NpcText, SecretPhrases))
		{
			num2 += 16;
		}
		if (exchange.CompletionState.Equals("player_only", StringComparison.OrdinalIgnoreCase) || exchange.CompletionState.Equals("timed_out", StringComparison.OrdinalIgnoreCase))
		{
			num2 -= 3;
		}
		return num2;
	}

	private static int ScoreChunkSummary(TranscriptChunkHeader chunk, HashSet<string> queryTokens, string promptLower, int day)
	{
		if (string.IsNullOrWhiteSpace(chunk.Summary))
		{
			return 0;
		}
		int num = Math.Max(0, day - chunk.DayRangeEnd);
		int num2 = chunk.ImportanceMax * 8 + Math.Max(0, 20 - num);
		num2 += CountOverlap(chunk.TopKeywords, queryTokens) * 6;
		if (promptLower.Contains("remember", StringComparison.Ordinal))
		{
			num2 += 2;
		}
		return num2;
	}

	private static string BuildPromptSnippet(TranscriptExchange exchange)
	{
		if (!string.IsNullOrWhiteSpace(exchange.PlayerText) && !string.IsNullOrWhiteSpace(exchange.NpcText))
		{
			return $"Player '{TrimForPrompt(exchange.PlayerText, 48)}' / NPC '{TrimForPrompt(exchange.NpcText, 48)}'.";
		}
		if (!string.IsNullOrWhiteSpace(exchange.PlayerText))
		{
			return "Player '" + TrimForPrompt(exchange.PlayerText, 88) + "'.";
		}
		return "NPC '" + TrimForPrompt(exchange.NpcText, 88) + "'.";
	}

	private static IEnumerable<string> BuildCharacterNGrams(string text, int gramSize, int maxCount)
	{
		string normalized = new string(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
		if (normalized.Length < gramSize)
		{
			yield break;
		}
		int count = 0;
		for (int i = 0; i <= normalized.Length - gramSize; i++)
		{
			if (count >= maxCount)
			{
				break;
			}
			yield return normalized.Substring(i, gramSize);
			count++;
		}
	}

	private static bool ContainsAny(string text, IEnumerable<string> phrases)
	{
		foreach (string phrase in phrases)
		{
			if (!string.IsNullOrWhiteSpace(phrase) && text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static int CountOverlap(IEnumerable<string> values, HashSet<string> queryTokens)
	{
		int num = 0;
		foreach (string item in values ?? Enumerable.Empty<string>())
		{
			if (!string.IsNullOrWhiteSpace(item) && queryTokens.Contains(item))
			{
				num++;
			}
		}
		return num;
	}

	private static int GetPayloadBytes(NpcTranscriptArchive archive)
	{
		return archive.Chunks.Sum((TranscriptChunkHeader chunk) => (!string.IsNullOrWhiteSpace(chunk.CompressedPayloadBase64)) ? chunk.CompressedPayloadBase64.Length : 0);
	}
}
