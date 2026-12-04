using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StardewLivingRPG.State;
using StardewLivingRPG.Utils;
using StardewValley;

namespace StardewLivingRPG.Systems;

public sealed class NpcIntentResolver
{
	private static readonly HashSet<string> AllowedCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"propose_quest", "adjust_reputation", "shift_interest_influence", "apply_market_modifier", "spread_rumor", "publish_rumor", "publish_article", "record_memory_fact", "record_town_event", "adjust_town_sentiment",
		"update_romance_profile", "propose_micro_date", "agree_meetup", "cancel_meetup", "adjust_npc_pair_emotion", "record_social_incident", "set_npc_pair_flag"
	};

	private static readonly HashSet<string> AllowedTemplates = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "gather_crop", "deliver_item", "mine_resource", "social_visit" };

	private static readonly HashSet<string> AllowedUrgency = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "low", "medium", "high" };

	private static readonly HashSet<string> AllowedInterests = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "farmers_circle", "shopkeepers_guild", "adventurers_club", "nature_keepers" };

	private static readonly HashSet<string> AllowedMemoryCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "preference", "promise", "event", "relationship", "secret" };

	private static readonly HashSet<string> AllowedPairEmotionAxes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "friendship", "anger", "jealousy", "envy", "trust", "admiration", "awkwardness" };

	private static readonly HashSet<string> AllowedTownEventKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "market", "social", "nature", "incident", "community" };

	private readonly RumorBoardService _rumorBoardService;

	private readonly NpcMemoryService _npcMemoryService;

	private readonly TownMemoryService _townMemoryService;

	private readonly bool _strictTemplateValidation;

	private readonly LoveLanguageEngineService? _loveLanguageEngineService;

	private readonly MeetupService? _meetupService;

	private static readonly string[] TemplateIdFieldNames = new string[4] { "template_id", "template", "templateId", "type" };

	public NpcIntentResolver(RumorBoardService rumorBoardService, NpcMemoryService npcMemoryService, TownMemoryService townMemoryService, bool strictTemplateValidation = false, LoveLanguageEngineService? loveLanguageEngineService = null, MeetupService? meetupService = null)
	{
		_rumorBoardService = rumorBoardService;
		_npcMemoryService = npcMemoryService;
		_townMemoryService = townMemoryService;
		_strictTemplateValidation = strictTemplateValidation;
		_loveLanguageEngineService = loveLanguageEngineService;
		_meetupService = meetupService;
	}

	public NpcIntentResolveResult ResolveFromStreamLine(SaveState state, string line, string? npcIdOverride = null)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(line);
		JsonElement rootElement = jsonDocument.RootElement;
		if (rootElement.TryGetProperty("intent_id", out var _) && rootElement.TryGetProperty("command", out var value2) && value2.ValueKind == JsonValueKind.String)
		{
			return ResolveEnvelope(state, rootElement, npcIdOverride);
		}
		if (rootElement.TryGetProperty("command", out var value3) && value3.ValueKind == JsonValueKind.Array)
		{
			string npcId = (rootElement.TryGetProperty("npc_id", out var value4) ? (value4.GetString() ?? "unknown") : "unknown");
			if (!string.IsNullOrWhiteSpace(npcIdOverride))
			{
				npcId = npcIdOverride;
			}
			foreach (JsonElement item in value3.EnumerateArray())
			{
				if (!item.TryGetProperty("name", out var value5) || value5.ValueKind != JsonValueKind.String || !item.TryGetProperty("arguments", out var value6))
				{
					continue;
				}
				JsonElement envelope = BuildEnvelopeFromLegacy(npcId, value5.GetString() ?? string.Empty, value6);
				return ResolveEnvelope(state, envelope, npcIdOverride);
			}
		}
		if (TryResolveEmbeddedMessageQuestPayload(state, rootElement, out NpcIntentResolveResult result, npcIdOverride))
		{
			return result;
		}
		return NpcIntentResolveResult.None;
	}

	private NpcIntentResolveResult ResolveEnvelope(SaveState state, JsonElement envelope, string? npcIdOverride = null)
	{
		string text = (envelope.TryGetProperty("command", out var value) ? (value.GetString() ?? string.Empty) : string.Empty);
		if (!AllowedCommands.Contains(text))
		{
			return NpcIntentResolveResult.Rejected("unknown command '" + text + "'", "E_COMMAND_UNKNOWN");
		}
		string npcId;
		if (string.IsNullOrWhiteSpace(npcIdOverride))
		{
			npcId = (envelope.TryGetProperty("npc_id", out var value2) ? (value2.GetString() ?? "unknown") : "unknown");
		}
		else
		{
			npcId = npcIdOverride;
		}
		string text2 = (envelope.TryGetProperty("intent_id", out var value3) ? (value3.GetString() ?? string.Empty) : string.Empty);
		if (string.IsNullOrWhiteSpace(text2))
		{
			return NpcIntentResolveResult.Rejected("missing intent_id", "E_INTENT_ID_MISSING");
		}
		if (state.Facts.ProcessedIntents.ContainsKey(text2))
		{
			return NpcIntentResolveResult.Duplicate(text2);
		}
		if (!envelope.TryGetProperty("arguments", out var value4) || value4.ValueKind != JsonValueKind.Object)
		{
			return NpcIntentResolveResult.Rejected("missing arguments object", "E_ARGUMENTS_MISSING");
		}
		string text3 = text.ToLowerInvariant();
		if (1 == 0)
		{
		}
		NpcIntentResolveResult result = text3 switch
		{
			"propose_quest" => ResolveProposeQuest(state, npcId, text2, value4), 
			"adjust_reputation" => ResolveAdjustReputation(state, npcId, text2, value4), 
			"shift_interest_influence" => ResolveShiftInterestInfluence(state, npcId, text2, value4), 
			"apply_market_modifier" => ResolveApplyMarketModifier(state, npcId, text2, value4), 
			"spread_rumor" => ResolveSpreadRumor(state, npcId, text2, value4), 
			"publish_rumor" => ResolvePublishRumor(state, npcId, text2, value4), 
			"publish_article" => ResolvePublishArticle(state, npcId, text2, value4), 
			"record_memory_fact" => ResolveRecordMemoryFact(state, npcId, text2, value4), 
			"record_town_event" => ResolveRecordTownEvent(state, npcId, text2, value4), 
			"adjust_town_sentiment" => ResolveAdjustTownSentiment(state, npcId, text2, value4), 
			"update_romance_profile" => ResolveUpdateRomanceProfile(state, npcId, text2, value4), 
			"propose_micro_date" => ResolveProposeMicroDate(state, npcId, text2, value4), 
			"agree_meetup" => ResolveAgreeMeetup(state, npcId, text2, value4), 
			"cancel_meetup" => ResolveCancelMeetup(state, npcId, text2, value4), 
			"adjust_npc_pair_emotion" => ResolveAdjustNpcPairEmotion(state, npcId, text2, value4), 
			"record_social_incident" => ResolveRecordSocialIncident(state, npcId, text2, value4), 
			"set_npc_pair_flag" => ResolveSetNpcPairFlag(state, npcId, text2, value4), 
			_ => NpcIntentResolveResult.Rejected("unhandled command '" + text + "'"), 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private NpcIntentResolveResult ResolveProposeQuest(SaveState state, string npcId, string intentId, JsonElement args)
	{
		string text = TemplateIdFieldNames.FirstOrDefault((string name) => args.TryGetProperty(name, out var value5) && value5.ValueKind == JsonValueKind.String);
		if (text == null)
		{
			return NpcIntentResolveResult.Rejected("propose_quest missing template_id");
		}
		JsonElement property = args.GetProperty(text);
		if (!args.TryGetProperty("target", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("propose_quest missing target");
		}
		if (!args.TryGetProperty("urgency", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("propose_quest missing urgency");
		}
		string text2 = property.GetString() ?? string.Empty;
		string target = value.GetString() ?? string.Empty;
		string text3 = value2.GetString() ?? string.Empty;
		int? requestedCount = null;
		if (args.TryGetProperty("count", out var value3))
		{
			if (value3.ValueKind != JsonValueKind.Number || !value3.TryGetInt32(out var value4))
			{
				return NpcIntentResolveResult.Rejected("propose_quest count must be an integer", "E_COUNT_INVALID");
			}
			if (value4 < 1 || value4 > 99)
			{
				return NpcIntentResolveResult.Rejected("propose_quest count out of range (1..99)", "E_COUNT_RANGE");
			}
			requestedCount = value4;
		}
		string text4 = ((!_strictTemplateValidation && TryRepairTemplateId(text2, out string repaired)) ? repaired : text2);
		if (!AllowedTemplates.Contains(text4))
		{
			return NpcIntentResolveResult.Rejected("invalid template_id '" + text2 + "'", "E_TEMPLATE_INVALID");
		}
		if (!AllowedUrgency.Contains(text3))
		{
			return NpcIntentResolveResult.Rejected("invalid urgency '" + text3 + "'", "E_URGENCY_INVALID");
		}
		if (HasUnexpectedArgs(args, text, "target", "urgency", "reward_hint", "count"))
		{
			return NpcIntentResolveResult.Rejected("propose_quest contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		QuestProposalResult questProposalResult = _rumorBoardService.CreateQuestFromNpcProposal(state, npcId, text4, target, text3, intentId, requestedCount);
		if (questProposalResult.IsDuplicate || string.IsNullOrWhiteSpace(questProposalResult.CreatedQuestId))
		{
			return NpcIntentResolveResult.Duplicate(intentId);
		}
		bool fallbackUsed = !string.Equals(questProposalResult.RequestedTemplate, questProposalResult.AppliedTemplate, StringComparison.OrdinalIgnoreCase) || !string.Equals((questProposalResult.RequestedTarget ?? string.Empty).Trim(), questProposalResult.AppliedTarget, StringComparison.OrdinalIgnoreCase) || !string.Equals(questProposalResult.RequestedUrgency, questProposalResult.AppliedUrgency, StringComparison.OrdinalIgnoreCase) || !string.Equals(text2, text4, StringComparison.OrdinalIgnoreCase);
		return NpcIntentResolveResult.Applied(intentId, "propose_quest", questProposalResult.CreatedQuestId, fallbackUsed, questProposalResult);
	}

	private static NpcIntentResolveResult ResolveAdjustReputation(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("target", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("adjust_reputation missing target");
		}
		if (!args.TryGetProperty("delta", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetInt32(out var value3))
		{
			return NpcIntentResolveResult.Rejected("adjust_reputation missing integer delta");
		}
		if (value3 < -10 || value3 > 10)
		{
			return NpcIntentResolveResult.Rejected("adjust_reputation delta out of range (-10..10)", "E_DELTA_RANGE");
		}
		if (HasUnexpectedArgs(args, "target", "delta", "reason"))
		{
			return NpcIntentResolveResult.Rejected("adjust_reputation contains unexpected argument fields");
		}
		string text = (value.GetString() ?? "unknown").Trim().ToLowerInvariant();
		state.Social.NpcReputation.TryGetValue(text, out var value4);
		state.Social.NpcReputation[text] = Math.Clamp(value4 + value3, -100, 100);
		MarkIntentProcessed(state, intentId, npcId, "adjust_reputation");
		state.Facts.Facts["npc:" + text + ":rep_adjusted:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "adjust_reputation", text, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveShiftInterestInfluence(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("interest", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("shift_interest_influence missing interest");
		}
		if (!args.TryGetProperty("delta", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetInt32(out var value3))
		{
			return NpcIntentResolveResult.Rejected("shift_interest_influence missing integer delta");
		}
		if (value3 < -5 || value3 > 5)
		{
			return NpcIntentResolveResult.Rejected("shift_interest_influence delta out of range (-5..5)");
		}
		if (HasUnexpectedArgs(args, "interest", "delta", "reason"))
		{
			return NpcIntentResolveResult.Rejected("shift_interest_influence contains unexpected argument fields");
		}
		string text = (value.GetString() ?? "").Trim().ToLowerInvariant();
		if (!AllowedInterests.Contains(text))
		{
			return NpcIntentResolveResult.Rejected("invalid interest '" + text + "'", "E_INTEREST_INVALID");
		}
		if (!state.Social.Interests.TryGetValue(text, out InterestState value4))
		{
			value4 = new InterestState();
			state.Social.Interests[text] = value4;
		}
		value4.Influence = Math.Clamp(value4.Influence + value3, -100, 100);
		MarkIntentProcessed(state, intentId, npcId, "shift_interest_influence");
		state.Facts.Facts["interest:" + text + ":shifted:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "shift_interest_influence", text, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveApplyMarketModifier(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("crop", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier missing crop");
		}
		if (!args.TryGetProperty("delta_pct", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetSingle(out var value3))
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier missing numeric delta_pct");
		}
		if (!args.TryGetProperty("duration_days", out var value4) || value4.ValueKind != JsonValueKind.Number || !value4.TryGetInt32(out var value5))
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier missing integer duration_days");
		}
		if (value3 < -0.15f || value3 > 0.15f)
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier delta_pct out of range (-0.15..0.15)", "E_DELTA_PCT_RANGE");
		}
		if (value5 < 1 || value5 > 7)
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier duration_days out of range (1..7)");
		}
		if (HasUnexpectedArgs(args, "crop", "delta_pct", "duration_days", "reason"))
		{
			return NpcIntentResolveResult.Rejected("apply_market_modifier contains unexpected argument fields");
		}
		string text = (value.GetString() ?? "parsnip").Trim().ToLowerInvariant();
		state.Economy.MarketEvents.Add(new MarketEventEntry
		{
			Id = "evt_" + intentId.Substring(0, Math.Min(12, intentId.Length)),
			Type = "npc_market_modifier",
			Crop = text,
			DeltaPct = value3,
			StartDay = state.Calendar.Day,
			EndDay = state.Calendar.Day + value5
		});
		MarkIntentProcessed(state, intentId, npcId, "apply_market_modifier");
		state.Facts.Facts["market:modifier:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "apply_market_modifier", text, fallbackUsed: false, null);
	}

	private NpcIntentResolveResult ResolveSpreadRumor(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("topic", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("spread_rumor missing topic");
		}
		if (!args.TryGetProperty("confidence", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetSingle(out var value3))
		{
			return NpcIntentResolveResult.Rejected("spread_rumor missing numeric confidence");
		}
		if (!args.TryGetProperty("target_group", out var value4) || value4.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("spread_rumor missing target_group");
		}
		if (value3 < 0f || value3 > 1f)
		{
			return NpcIntentResolveResult.Rejected("spread_rumor confidence out of range (0..1)", "E_CONFIDENCE_RANGE");
		}
		if (HasUnexpectedArgs(args, "topic", "confidence", "target_group", "target_npc"))
		{
			return NpcIntentResolveResult.Rejected("spread_rumor contains unexpected argument fields");
		}
		string text = (value.GetString() ?? string.Empty).Trim();
		string text2 = (value4.GetString() ?? "town").Trim();
		string directRecipientNpc = ((args.TryGetProperty("target_npc", out var value5) && value5.ValueKind == JsonValueKind.String) ? (value5.GetString() ?? string.Empty).Trim() : string.Empty);
		if (string.IsNullOrWhiteSpace(text))
		{
			return NpcIntentResolveResult.Rejected("spread_rumor topic cannot be empty");
		}
		if (string.IsNullOrWhiteSpace(text2))
		{
			text2 = "town";
		}
		string sourceNpc = (string.IsNullOrWhiteSpace(npcId) ? "town" : npcId.Trim());
		GameLocation currentLocation = Game1.currentLocation;
		string location = ((currentLocation != null) ? currentLocation.Name : null) ?? "Town";
		string text3 = _townMemoryService.SpreadRumor(state, sourceNpc, text, text2, value3, state.Calendar.Day, location, "npc", directRecipientNpc);
		if (string.IsNullOrWhiteSpace(text3))
		{
			return NpcIntentResolveResult.Rejected("spread_rumor could not be recorded", "E_RUMOR_RECORD_FAILED");
		}
		MarkIntentProcessed(state, intentId, npcId, "spread_rumor");
		state.Facts.Facts["rumor:spread:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "spread_rumor", text3, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolvePublishRumor(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("topic", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("publish_rumor missing topic");
		}
		if (!args.TryGetProperty("confidence", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetSingle(out var value3))
		{
			return NpcIntentResolveResult.Rejected("publish_rumor missing numeric confidence");
		}
		if (!args.TryGetProperty("target_group", out var value4) || value4.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("publish_rumor missing target_group");
		}
		if (value3 < 0f || value3 > 1f)
		{
			return NpcIntentResolveResult.Rejected("publish_rumor confidence out of range (0..1)", "E_CONFIDENCE_RANGE");
		}
		if (HasUnexpectedArgs(args, "topic", "confidence", "target_group", "title", "content"))
		{
			return NpcIntentResolveResult.Rejected("publish_rumor contains unexpected argument fields");
		}
		string text = (value.GetString() ?? "town news").Trim();
		string value5 = (value4.GetString() ?? "town").Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return NpcIntentResolveResult.Rejected("publish_rumor topic cannot be empty");
		}
		if (string.IsNullOrWhiteSpace(value5))
		{
			value5 = "town";
		}
		int num = Enumerable.Count(state.Newspaper.Articles, (NewspaperArticle a) => a.Day == state.Calendar.Day && a.Category.Equals("social", StringComparison.OrdinalIgnoreCase));
		if (num >= 1)
		{
			return NpcIntentResolveResult.Rejected("rumor limit reached for today (1)", "E_RUMOR_LIMIT");
		}
		string text2 = ((args.TryGetProperty("title", out var value6) && value6.ValueKind == JsonValueKind.String) ? (value6.GetString() ?? string.Empty).Trim() : text);
		string text3 = ((args.TryGetProperty("content", out var value7) && value7.ValueKind == JsonValueKind.String) ? (value7.GetString() ?? string.Empty).Trim() : text);
		if (string.IsNullOrWhiteSpace(text2))
		{
			text2 = text;
		}
		if (string.IsNullOrWhiteSpace(text3))
		{
			text3 = text;
		}
		NewspaperArticle item = new NewspaperArticle
		{
			Title = SkinTextSanitizer.Sanitize(text2),
			Content = SkinTextSanitizer.Sanitize(text3),
			Category = "social",
			SourceNpc = npcId,
			IsNpcPublished = true,
			Day = state.Calendar.Day,
			ExpirationDay = state.Calendar.Day + 3
		};
		state.Newspaper.Articles.Add(item);
		MarkIntentProcessed(state, intentId, npcId, "publish_rumor");
		state.Facts.Facts["rumor:published:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "publish_rumor", text2, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolvePublishArticle(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("title", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("publish_article missing title");
		}
		if (!args.TryGetProperty("content", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("publish_article missing content");
		}
		if (!args.TryGetProperty("category", out var value3) || value3.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("publish_article missing category");
		}
		string text = value3.GetString() ?? "community";
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "community", "market", "social", "nature" };
		if (!hashSet.Contains(text))
		{
			return NpcIntentResolveResult.Rejected("invalid category '" + text + "'", "E_CATEGORY_INVALID");
		}
		if (HasUnexpectedArgs(args, "title", "content", "category"))
		{
			return NpcIntentResolveResult.Rejected("publish_article contains unexpected argument fields");
		}
		string text2 = (value.GetString() ?? string.Empty).Trim();
		string text3 = (value2.GetString() ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text2) || string.IsNullOrWhiteSpace(text3))
		{
			return NpcIntentResolveResult.Rejected("publish_article title/content cannot be empty");
		}
		int num = Enumerable.Count(state.Newspaper.Articles, (NewspaperArticle a) => a.Day == state.Calendar.Day && !a.Category.Equals("social", StringComparison.OrdinalIgnoreCase));
		if (num >= 2)
		{
			return NpcIntentResolveResult.Rejected("NPC article limit reached for today (2)", "E_ARTICLE_LIMIT");
		}
		NewspaperArticle item = new NewspaperArticle
		{
			Title = text2,
			Content = text3,
			Category = text,
			SourceNpc = npcId,
			IsNpcPublished = true,
			Day = state.Calendar.Day,
			ExpirationDay = state.Calendar.Day + 14
		};
		state.Newspaper.Articles.Add(item);
		MarkIntentProcessed(state, intentId, npcId, "publish_article");
		return NpcIntentResolveResult.Applied(intentId, "publish_article", text2, fallbackUsed: false, null);
	}

	private NpcIntentResolveResult ResolveRecordMemoryFact(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (HasUnexpectedArgs(args, "category", "text", "weight", "reason", "target", "summary", "message", "note", "context", "visibility", "status"))
		{
			return NpcIntentResolveResult.Rejected("record_memory_fact contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		string text = ResolveMemoryCategory(args);
		if (!AllowedMemoryCategories.Contains(text))
		{
			return NpcIntentResolveResult.Rejected("record_memory_fact missing category", "E_MEMORY_CATEGORY_INVALID");
		}
		string text2 = ResolveMemoryText(args);
		if (text2.Length < 8 || text2.Length > 140)
		{
			return NpcIntentResolveResult.Rejected("record_memory_fact text length out of range (8..140)", "E_MEMORY_TEXT_INVALID");
		}
		int value = 2;
		if (args.TryGetProperty("weight", out var value2))
		{
			if (value2.ValueKind != JsonValueKind.Number || !value2.TryGetInt32(out value))
			{
				return NpcIntentResolveResult.Rejected("record_memory_fact weight must be an integer", "E_MEMORY_WEIGHT_RANGE");
			}
			if (value < 1 || value > 5)
			{
				return NpcIntentResolveResult.Rejected("record_memory_fact weight out of range (1..5)", "E_MEMORY_WEIGHT_RANGE");
			}
		}
		if (!state.NpcMemory.Profiles.TryGetValue(npcId, out NpcMemoryProfile value3))
		{
			value3 = null;
		}
		string prefix = $"memory:fact:day:{state.Calendar.Day}:{npcId}:";
		int num = CountFactKeysWithPrefix(state, prefix);
		if (num >= 2)
		{
			return NpcIntentResolveResult.Rejected("record_memory_fact daily cap reached (2)", "E_MEMORY_DAILY_CAP");
		}
		if (value3 != null && value3.Facts.Any((NpcMemoryFact f) => string.Equals(f.Text, text2, StringComparison.OrdinalIgnoreCase)))
		{
			return NpcIntentResolveResult.Rejected("record_memory_fact duplicate text", "E_MEMORY_DUPLICATE");
		}
		string visibility = ResolveMemoryVisibility(args, text);
		string status = ResolveMemoryStatus(args, text);
		_npcMemoryService.WriteFact(state, npcId, text, text2, state.Calendar.Day, value, visibility, status, "npc_command", intentId);
		MarkIntentProcessed(state, intentId, npcId, "record_memory_fact");
		state.Facts.Facts["memory:fact:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Facts.Facts[$"memory:fact:day:{state.Calendar.Day}:{npcId}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		string outcomeId = "memory:" + npcId + ":" + text;
		bool fallbackUsed = !args.TryGetProperty("category", out var value4) || value4.ValueKind != JsonValueKind.String || !args.TryGetProperty("text", out var value5) || value5.ValueKind != JsonValueKind.String;
		return NpcIntentResolveResult.Applied(intentId, "record_memory_fact", outcomeId, fallbackUsed, null);
	}

	private static string ResolveMemoryCategory(JsonElement args)
	{
		if (args.TryGetProperty("category", out var value) && value.ValueKind == JsonValueKind.String)
		{
			string text = NormalizeMemoryCategory(value.GetString());
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text;
			}
		}
		string text2 = BuildMemoryInferenceSource(args);
		if (ContainsAnyToken(text2, "secret", "between us", "don't tell", "dont tell", "private", "confidential", "keep this private"))
		{
			return "secret";
		}
		if (ContainsAnyToken(text2, "like", "likes", "liked", "love", "loves", "favorite", "favourite", "prefer", "prefers", "enjoy", "enjoys", "dislike", "dislikes", "hate", "hates", "allergic"))
		{
			return "preference";
		}
		if (ContainsAnyToken(text2, "promise", "promised", "pledge", "pledged", "swore", "will", "i'll", "ill", "going to", "plan", "planned", "intend", "intends", "agreed", "commit", "committed", "owes", "owe"))
		{
			return "promise";
		}
		if (ContainsAnyToken(text2, "friend", "friends", "trust", "trusted", "trusts", "respect", "respects", "upset", "angry", "apologized", "apologised", "forgave", "forgiven", "close", "distant", "relationship", "dispute", "argument"))
		{
			return "relationship";
		}
		return "event";
	}

	private static string ResolveMemoryText(JsonElement args)
	{
		if (TryReadStringArg(args, "text", out string value))
		{
			return ClampMemoryText(value);
		}
		if (TryReadStringArg(args, "message", out string value2))
		{
			return ClampMemoryText(value2);
		}
		if (TryReadStringArg(args, "summary", out string value3))
		{
			return ClampMemoryText(value3);
		}
		if (TryReadStringArg(args, "note", out string value4))
		{
			return ClampMemoryText(value4);
		}
		bool flag = TryReadStringArg(args, "reason", out string value5);
		bool flag2 = TryReadStringArg(args, "target", out string value6);
		if (flag & flag2)
		{
			return ClampMemoryText("Regarding " + value6 + ": " + value5);
		}
		if (flag)
		{
			return ClampMemoryText(value5);
		}
		if (flag2)
		{
			return ClampMemoryText("Note about " + value6);
		}
		return string.Empty;
	}

	private static string BuildMemoryInferenceSource(JsonElement args)
	{
		List<string> list = new List<string>();
		if (TryReadStringArg(args, "text", out string value))
		{
			list.Add(value);
		}
		if (TryReadStringArg(args, "message", out string value2))
		{
			list.Add(value2);
		}
		if (TryReadStringArg(args, "summary", out string value3))
		{
			list.Add(value3);
		}
		if (TryReadStringArg(args, "note", out string value4))
		{
			list.Add(value4);
		}
		if (TryReadStringArg(args, "reason", out string value5))
		{
			list.Add(value5);
		}
		if (TryReadStringArg(args, "target", out string value6))
		{
			list.Add(value6);
		}
		if (TryReadStringArg(args, "context", out string value7))
		{
			list.Add(value7);
		}
		return string.Join(' ', list).Trim().ToLowerInvariant();
	}

	private static string NormalizeMemoryCategory(string? raw)
	{
		string text = (raw ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"preference" => "preference", 
			"promise" => "promise", 
			"secret" => "secret", 
			"relationship" => "relationship", 
			"event" => "event", 
			"pref" => "preference", 
			"rel" => "relationship", 
			_ => string.Empty, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string ResolveMemoryVisibility(JsonElement args, string category)
	{
		if (args.TryGetProperty("visibility", out var value) && value.ValueKind == JsonValueKind.String)
		{
			string text = (value.GetString() ?? string.Empty).Trim().ToLowerInvariant();
			if (1 == 0)
			{
			}
			string result;
			if (text == "private")
			{
				result = "private";
			}
			else
			{
				result = ((!(text == "shareable")) ? "npc_only" : "shareable");
			}
			if (1 == 0)
			{
			}
			return result;
		}
		return string.Equals(category, "secret", StringComparison.OrdinalIgnoreCase) ? "private" : "npc_only";
	}

	private static string ResolveMemoryStatus(JsonElement args, string category)
	{
		if (args.TryGetProperty("status", out var value) && value.ValueKind == JsonValueKind.String)
		{
			string text = (value.GetString() ?? string.Empty).Trim().ToLowerInvariant();
			if (1 == 0)
			{
			}
			string result = text switch
			{
				"kept" => "kept", 
				"broken" => "broken", 
				"resolved" => "resolved", 
				_ => "active", 
			};
			if (1 == 0)
			{
			}
			return result;
		}
		return string.Equals(category, "secret", StringComparison.OrdinalIgnoreCase) ? "resolved" : "active";
	}

	private static bool TryReadStringArg(JsonElement args, string key, out string value)
	{
		value = string.Empty;
		if (!args.TryGetProperty(key, out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return false;
		}
		value = (value2.GetString() ?? string.Empty).Trim();
		return !string.IsNullOrWhiteSpace(value);
	}

	private static bool ContainsAnyToken(string text, params string[] tokens)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		foreach (string value in tokens)
		{
			if (!string.IsNullOrWhiteSpace(value) && text.Contains(value, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static string ClampMemoryText(string value)
	{
		string text = (value ?? string.Empty).Trim();
		if (text.Length <= 140)
		{
			return text;
		}
		return text.Substring(0, 140).TrimEnd();
	}

	private NpcIntentResolveResult ResolveRecordTownEvent(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("kind", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_town_event missing kind", "E_TOWN_EVENT_KIND_INVALID");
		}
		if (!args.TryGetProperty("summary", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_town_event missing summary", "E_TOWN_EVENT_SUMMARY_INVALID");
		}
		if (!args.TryGetProperty("location", out var value3) || value3.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_town_event missing location", "E_TOWN_EVENT_LOCATION_INVALID");
		}
		if (!args.TryGetProperty("severity", out var value4) || value4.ValueKind != JsonValueKind.Number || !value4.TryGetInt32(out var value5))
		{
			return NpcIntentResolveResult.Rejected("record_town_event missing integer severity", "E_TOWN_EVENT_SEVERITY_RANGE");
		}
		if (!args.TryGetProperty("visibility", out var value6) || value6.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_town_event missing visibility", "E_TOWN_EVENT_VISIBILITY_INVALID");
		}
		string text = (value2.GetString() ?? string.Empty).Trim();
		if (text.Length < 4)
		{
			return NpcIntentResolveResult.Rejected("record_town_event summary length too short (min 4)", "E_TOWN_EVENT_SUMMARY_INVALID");
		}
		if (text.Length > 220)
		{
			text = text.Substring(0, 220).TrimEnd();
		}
		string text2 = (value3.GetString() ?? string.Empty).Trim();
		if (text2.Length < 1)
		{
			return NpcIntentResolveResult.Rejected("record_town_event location length too short (min 1)", "E_TOWN_EVENT_LOCATION_INVALID");
		}
		if (text2.Length > 60)
		{
			text2 = text2.Substring(0, 60).TrimEnd();
		}
		if (value5 < 1 || value5 > 5)
		{
			return NpcIntentResolveResult.Rejected("record_town_event severity out of range (1..5)", "E_TOWN_EVENT_SEVERITY_RANGE");
		}
		string[] tags = Array.Empty<string>();
		if (args.TryGetProperty("tags", out var value7) && value7.ValueKind == JsonValueKind.Array)
		{
			List<string> list = new List<string>();
			foreach (JsonElement item in value7.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.String)
				{
					continue;
				}
				string text3 = NormalizeTownEventToken(item.GetString());
				if (text3.Length < 2)
				{
					continue;
				}
				if (text3.Length > 24)
				{
					text3 = text3.Substring(0, 24).TrimEnd('_');
				}
				if (!NewspaperService.GameRecordedEventTags.Contains(text3))
				{
					if (!list.Contains(text3, StringComparer.OrdinalIgnoreCase))
					{
						list.Add(text3);
					}
					if (list.Count >= 5)
					{
						break;
					}
				}
			}
			tags = list.ToArray();
		}
		string text4 = (value.GetString() ?? string.Empty).Trim();
		string text5 = ResolveTownEventKind(text4, text, text2, tags, out var fallbackUsed);
		if (!AllowedTownEventKinds.Contains(text5))
		{
			return NpcIntentResolveResult.Rejected("invalid kind '" + text4 + "'", "E_TOWN_EVENT_KIND_INVALID");
		}
		string text6 = (value6.GetString() ?? string.Empty).Trim();
		string text7 = ResolveTownEventVisibility(text6, text, text2, tags, out var fallbackUsed2);
		if ((!(text7 == "local") && !(text7 == "public")) || 1 == 0)
		{
			return NpcIntentResolveResult.Rejected("invalid visibility '" + text6 + "'", "E_TOWN_EVENT_VISIBILITY_INVALID");
		}
		string prefix = $"town:event:day:{state.Calendar.Day}:";
		int num = CountFactKeysWithPrefix(state, prefix);
		if (num >= 2)
		{
			return NpcIntentResolveResult.Rejected("record_town_event daily cap reached (2)", "E_TOWN_EVENT_DAILY_CAP");
		}
		_townMemoryService.RecordEvent(state, text5, text, text2, state.Calendar.Day, value5, text7, npcId, tags);
		MarkIntentProcessed(state, intentId, npcId, "record_town_event");
		state.Facts.Facts["town:event:" + intentId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Facts.Facts[$"town:event:day:{state.Calendar.Day}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		string outcomeId = "town_event:" + text5;
		bool fallbackUsed3 = fallbackUsed | fallbackUsed2;
		return NpcIntentResolveResult.Applied(intentId, "record_town_event", outcomeId, fallbackUsed3, null);
	}

	private static string ResolveTownEventKind(string rawKind, string summary, string location, IReadOnlyList<string> tags, out bool fallbackUsed)
	{
		string text = NormalizeTownEventToken(rawKind);
		if (AllowedTownEventKinds.Contains(text))
		{
			fallbackUsed = false;
			return text;
		}
		string text2 = BuildTownEventInferenceSource(text, summary, location, tags);
		if (ContainsAnyToken(text2, "market", "price", "prices", "shop", "shops", "merchant", "merchants", "trade", "supply", "demand", "stock", "scarcity", "shortage", "surplus", "oversupply"))
		{
			fallbackUsed = true;
			return "market";
		}
		if (ContainsAnyToken(text2, "social", "festival", "party", "dance", "celebration", "feast", "fair", "gathering", "meetup", "snowball", "blitz", "luau", "chat"))
		{
			fallbackUsed = true;
			return "social";
		}
		if (ContainsAnyToken(text2, "nature", "weather", "storm", "rain", "snow", "wind", "frost", "heat", "river", "forest", "wildlife", "season"))
		{
			fallbackUsed = true;
			return "nature";
		}
		if (ContainsAnyToken(text2, "incident", "accident", "injury", "danger", "monster", "fire", "faint", "collapse", "panic", "theft", "fight", "outage", "crash"))
		{
			fallbackUsed = true;
			return "incident";
		}
		if (ContainsAnyToken(text2, "community", "town", "square", "board", "cleanup", "volunteer", "meeting", "repair", "support", "project"))
		{
			fallbackUsed = true;
			return "community";
		}
		fallbackUsed = true;
		return "community";
	}

	private static string ResolveTownEventVisibility(string rawVisibility, string summary, string location, IReadOnlyList<string> tags, out bool fallbackUsed)
	{
		string text = NormalizeTownEventToken(rawVisibility);
		if ((text == "public" || text == "local") ? true : false)
		{
			fallbackUsed = false;
			return text;
		}
		string text2 = BuildTownEventInferenceSource(text, summary, location, tags);
		if (ContainsAnyToken(text2, "public", "town", "square", "crowd", "dozens", "festival", "community", "villagers", "market"))
		{
			fallbackUsed = true;
			return "public";
		}
		fallbackUsed = true;
		return "local";
	}

	private static string BuildTownEventInferenceSource(string seed, string summary, string location, IReadOnlyList<string> tags)
	{
		List<string> list = new List<string> { seed, summary, location };
		if (tags != null)
		{
			list.AddRange(tags.Where((string t) => !string.IsNullOrWhiteSpace(t)));
		}
		return string.Join(' ', list).Trim().ToLowerInvariant();
	}

	private static string NormalizeTownEventToken(string? raw)
	{
		string text = (raw ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		text = text.Replace("-", "_", StringComparison.Ordinal).Replace(" ", "_", StringComparison.Ordinal);
		while (text.Contains("__", StringComparison.Ordinal))
		{
			text = text.Replace("__", "_", StringComparison.Ordinal);
		}
		return text.Trim('_');
	}

	private NpcIntentResolveResult ResolveUpdateRomanceProfile(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (_loveLanguageEngineService == null)
		{
			return NpcIntentResolveResult.Rejected("romance engine unavailable", "E_ROMANCE_ENGINE_UNAVAILABLE");
		}
		if (HasUnexpectedArgs(args, "detected_signals", "signal_deltas", "trust_delta", "safety_delta", "next_beat", "confidence", "evidence"))
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		if (!args.TryGetProperty("signal_deltas", out var value) || value.ValueKind != JsonValueKind.Object)
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile missing signal_deltas object", "E_ROMANCE_SIGNAL_DELTAS_MISSING");
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (JsonProperty item in value.EnumerateObject())
		{
			if (item.Value.ValueKind != JsonValueKind.Number || !item.Value.TryGetInt32(out var value2))
			{
				return NpcIntentResolveResult.Rejected("signal_deltas." + item.Name + " must be an integer", "E_ROMANCE_SIGNAL_DELTA_INVALID");
			}
			string text = item.Name.Trim();
			if (!string.IsNullOrWhiteSpace(text))
			{
				dictionary[text] = Math.Clamp(value2, -5, 5);
			}
		}
		if (dictionary.Count == 0)
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile requires at least one signal delta", "E_ROMANCE_SIGNAL_DELTAS_EMPTY");
		}
		if (!args.TryGetProperty("trust_delta", out var value3) || value3.ValueKind != JsonValueKind.Number || !value3.TryGetInt32(out var value4))
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile missing integer trust_delta", "E_ROMANCE_TRUST_DELTA_INVALID");
		}
		if (!args.TryGetProperty("safety_delta", out var value5) || value5.ValueKind != JsonValueKind.Number || !value5.TryGetInt32(out var value6))
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile missing integer safety_delta", "E_ROMANCE_SAFETY_DELTA_INVALID");
		}
		if (!args.TryGetProperty("next_beat", out var value7) || value7.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile missing next_beat", "E_ROMANCE_NEXT_BEAT_INVALID");
		}
		float value8 = 1f;
		if (args.TryGetProperty("confidence", out var value9) && (value9.ValueKind != JsonValueKind.Number || !value9.TryGetSingle(out value8)))
		{
			return NpcIntentResolveResult.Rejected("update_romance_profile confidence must be numeric", "E_ROMANCE_CONFIDENCE_RANGE");
		}
		string evidence = ((args.TryGetProperty("evidence", out var value10) && value10.ValueKind == JsonValueKind.String) ? (value10.GetString() ?? string.Empty) : string.Empty);
		RomanceProfileUpdateCommand command = new RomanceProfileUpdateCommand
		{
			SignalDeltas = dictionary,
			TrustDelta = value4,
			SafetyDelta = value6,
			NextBeat = (value7.GetString() ?? string.Empty),
			Confidence = value8,
			Evidence = evidence
		};
		LoveLanguageApplyResult loveLanguageApplyResult = _loveLanguageEngineService.ApplyProfileUpdate(state, npcId, intentId, command);
		if (!loveLanguageApplyResult.Applied)
		{
			state.Telemetry.Daily.RomanceCommandsRejected++;
			IncrementCounter(state.Telemetry.Daily.RomanceRejectByReason, loveLanguageApplyResult.ReasonCode);
			return NpcIntentResolveResult.Rejected(loveLanguageApplyResult.Reason, loveLanguageApplyResult.ReasonCode);
		}
		MarkIntentProcessed(state, intentId, npcId, "update_romance_profile");
		state.Telemetry.Daily.WorldMutations++;
		state.Telemetry.Daily.RomanceCommandsApplied++;
		foreach (string key in loveLanguageApplyResult.AppliedAxisDeltas.Keys)
		{
			IncrementCounter(state.Telemetry.Daily.RomanceAxisUpdatesByType, key);
		}
		string outcomeId = (string.IsNullOrWhiteSpace(loveLanguageApplyResult.OutcomeId) ? ("romance_profile:" + npcId) : loveLanguageApplyResult.OutcomeId);
		return NpcIntentResolveResult.Applied(intentId, "update_romance_profile", outcomeId, fallbackUsed: false, null);
	}

	private NpcIntentResolveResult ResolveProposeMicroDate(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (_loveLanguageEngineService == null)
		{
			return NpcIntentResolveResult.Rejected("romance engine unavailable", "E_ROMANCE_ENGINE_UNAVAILABLE");
		}
		if (HasUnexpectedArgs(args, "objective_type", "objective_payload", "reward_bundle", "expiry_days", "tone"))
		{
			return NpcIntentResolveResult.Rejected("propose_micro_date contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		if (!args.TryGetProperty("objective_type", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("propose_micro_date missing objective_type", "E_ROMANCE_MICRO_DATE_OBJECTIVE_INVALID");
		}
		if (!args.TryGetProperty("objective_payload", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("propose_micro_date missing objective_payload", "E_ROMANCE_MICRO_DATE_PAYLOAD_INVALID");
		}
		if (!args.TryGetProperty("reward_bundle", out var value3) || value3.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("propose_micro_date missing reward_bundle", "E_ROMANCE_MICRO_DATE_REWARD_INVALID");
		}
		int value4 = 2;
		if (args.TryGetProperty("expiry_days", out var value5) && (value5.ValueKind != JsonValueKind.Number || !value5.TryGetInt32(out value4)))
		{
			return NpcIntentResolveResult.Rejected("propose_micro_date expiry_days must be an integer", "E_ROMANCE_MICRO_DATE_EXPIRY_INVALID");
		}
		MicroDateProposalCommand command = new MicroDateProposalCommand
		{
			ObjectiveType = (value.GetString() ?? string.Empty),
			ObjectivePayload = (value2.GetString() ?? string.Empty),
			RewardBundle = (value3.GetString() ?? string.Empty),
			ExpiryDays = value4
		};
		LoveLanguageApplyResult loveLanguageApplyResult = _loveLanguageEngineService.ApplyMicroDateProposal(state, npcId, intentId, command);
		if (!loveLanguageApplyResult.Applied)
		{
			state.Telemetry.Daily.RomanceCommandsRejected++;
			IncrementCounter(state.Telemetry.Daily.RomanceRejectByReason, loveLanguageApplyResult.ReasonCode);
			return NpcIntentResolveResult.Rejected(loveLanguageApplyResult.Reason, loveLanguageApplyResult.ReasonCode);
		}
		MarkIntentProcessed(state, intentId, npcId, "propose_micro_date");
		state.Telemetry.Daily.WorldMutations++;
		state.Telemetry.Daily.RomanceCommandsApplied++;
		state.Telemetry.Daily.RomanceMicroDatesIssued++;
		TryScheduleMeetupForMicroDate(state, npcId, command);
		string outcomeId = (string.IsNullOrWhiteSpace(loveLanguageApplyResult.OutcomeId) ? $"micro_date:{npcId}:{state.Calendar.Day}" : loveLanguageApplyResult.OutcomeId);
		return NpcIntentResolveResult.Applied(intentId, "propose_micro_date", outcomeId, fallbackUsed: false, null);
	}

	private void TryScheduleMeetupForMicroDate(SaveState state, string npcId, MicroDateProposalCommand command)
	{
		if (_meetupService != null && string.Equals(command.ObjectiveType?.Trim(), "meet_time_location", StringComparison.OrdinalIgnoreCase) && MeetupService.TryParseTime(command.ObjectivePayload, out var time) && _meetupService.TryParsePlace(command.ObjectivePayload, npcId, spokenByNpc: true, out string placeKey))
		{
			_meetupService.TrySchedule(state, npcId, placeKey, MeetupService.ResolveDayOffset(command.ObjectivePayload, time), time, out MeetupEntry _, out string _, out string _);
		}
	}

	private NpcIntentResolveResult ResolveAgreeMeetup(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (_meetupService == null)
		{
			return NpcIntentResolveResult.Rejected("meetups unavailable", "E_MEETUP_UNAVAILABLE");
		}
		if (HasUnexpectedArgs(args, "place", "location", "time", "day", "date"))
		{
			return NpcIntentResolveResult.Rejected("agree_meetup contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		if ((!args.TryGetProperty("place", out var value) && !args.TryGetProperty("location", out value)) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("agree_meetup missing place", "E_MEETUP_PLACE_UNKNOWN");
		}
		if (!args.TryGetProperty("time", out var value2) || value2.ValueKind != JsonValueKind.String || !MeetupService.TryParseTime(value2.GetString(), out var time))
		{
			return NpcIntentResolveResult.Rejected("agree_meetup needs a time like 19:00 or 7pm", "E_MEETUP_TIME_INVALID");
		}
		string text = (((args.TryGetProperty("day", out var value3) || args.TryGetProperty("date", out value3)) && value3.ValueKind == JsonValueKind.String) ? value3.GetString() : null);
		if (!string.IsNullOrWhiteSpace(text) && !MeetupService.TryParseDayOffset(text, time, out var _))
		{
			return NpcIntentResolveResult.Rejected("agree_meetup day must be today, tomorrow, a weekday or a day of the month", "E_MEETUP_DAY_INVALID");
		}
		if (!_meetupService.TryNormalizePlaceArgument(value.GetString(), npcId, out string placeKey))
		{
			return NpcIntentResolveResult.Rejected("'" + value.GetString() + "' is not a place villagers can meet at", "E_MEETUP_PLACE_UNKNOWN");
		}
		if (!_meetupService.TrySchedule(state, npcId, placeKey, MeetupService.ResolveDayOffset(text, time), time, out MeetupEntry entry, out string reasonCode, out string reason))
		{
			return NpcIntentResolveResult.Rejected(reason, reasonCode);
		}
		MarkIntentProcessed(state, intentId, npcId, "agree_meetup");
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "agree_meetup", entry.MeetupId, fallbackUsed: false, null);
	}

	private NpcIntentResolveResult ResolveCancelMeetup(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (_meetupService == null)
		{
			return NpcIntentResolveResult.Rejected("meetups unavailable", "E_MEETUP_UNAVAILABLE");
		}
		if (HasUnexpectedArgs(args, "reason"))
		{
			return NpcIntentResolveResult.Rejected("cancel_meetup contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		if (!_meetupService.TryCancelByPlayer(state, npcId, out MeetupEntry entry))
		{
			return NpcIntentResolveResult.Rejected("no planned meetup with " + npcId, "E_MEETUP_NONE");
		}
		MarkIntentProcessed(state, intentId, npcId, "cancel_meetup");
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "cancel_meetup", entry.MeetupId, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveAdjustTownSentiment(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("axis", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment missing axis", "E_SENTIMENT_AXIS_INVALID");
		}
		if (!args.TryGetProperty("delta", out var value2) || value2.ValueKind != JsonValueKind.Number || !value2.TryGetInt32(out var value3))
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment missing integer delta", "E_SENTIMENT_DELTA_RANGE");
		}
		if (HasUnexpectedArgs(args, "axis", "delta", "reason"))
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		string text = (value.GetString() ?? string.Empty).Trim().ToLowerInvariant();
		bool flag;
		switch (text)
		{
		case "economy":
		case "community":
		case "environment":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return NpcIntentResolveResult.Rejected("invalid axis '" + text + "'", "E_SENTIMENT_AXIS_INVALID");
		}
		if (value3 < -5 || value3 > 5)
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment delta out of range (-5..5)", "E_SENTIMENT_DELTA_RANGE");
		}
		if (args.TryGetProperty("reason", out var value4))
		{
			if (value4.ValueKind != JsonValueKind.String)
			{
				return NpcIntentResolveResult.Rejected("adjust_town_sentiment reason must be a string", "E_SENTIMENT_REASON_INVALID");
			}
			string text2 = (value4.GetString() ?? string.Empty).Trim();
			if (text2.Length > 120)
			{
				return NpcIntentResolveResult.Rejected("adjust_town_sentiment reason length exceeds 120", "E_SENTIMENT_REASON_INVALID");
			}
		}
		int day = state.Calendar.Day;
		string prefix = $"sentiment:npc-axis:{day}:{npcId}:{text}:";
		if (HasFactKeyWithPrefix(state, prefix))
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment npc-axis daily cap reached (1)", "E_SENTIMENT_NPC_AXIS_CAP");
		}
		string prefix2 = $"sentiment:axis:{day}:{text}:delta:";
		int num = SumSignedDeltaFacts(state, prefix2);
		int value5 = num + value3;
		if (Math.Abs(value5) > 10)
		{
			return NpcIntentResolveResult.Rejected("adjust_town_sentiment daily axis cap exceeded (abs net > 10)", "E_SENTIMENT_DAILY_AXIS_CAP");
		}
		switch (text)
		{
		case "economy":
			state.Social.TownSentiment.Economy = Math.Clamp(state.Social.TownSentiment.Economy + value3, -100, 100);
			break;
		case "community":
			state.Social.TownSentiment.Community = Math.Clamp(state.Social.TownSentiment.Community + value3, -100, 100);
			break;
		case "environment":
			state.Social.TownSentiment.Environment = Math.Clamp(state.Social.TownSentiment.Environment + value3, -100, 100);
			break;
		}
		MarkIntentProcessed(state, intentId, npcId, "adjust_town_sentiment");
		state.Facts.Facts[$"sentiment:axis:{day}:{text}:delta:{value3}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = day,
			Source = "npc_command"
		};
		state.Facts.Facts[$"sentiment:npc-axis:{day}:{npcId}:{text}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "adjust_town_sentiment", text, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveAdjustNpcPairEmotion(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("target_npc", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion missing target_npc", "E_PAIR_TARGET_INVALID");
		}
		if (!args.TryGetProperty("axis", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion missing axis", "E_PAIR_AXIS_INVALID");
		}
		if (!args.TryGetProperty("delta", out var value3) || value3.ValueKind != JsonValueKind.Number || !value3.TryGetInt32(out var value4))
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion missing integer delta", "E_PAIR_DELTA_INVALID");
		}
		if (HasUnexpectedArgs(args, "target_npc", "axis", "delta", "reason"))
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		string text = (value.GetString() ?? string.Empty).Trim();
		string text2 = (value2.GetString() ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion target_npc cannot be empty", "E_PAIR_TARGET_INVALID");
		}
		if (!AllowedPairEmotionAxes.Contains(text2))
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion invalid axis '" + text2 + "'", "E_PAIR_AXIS_INVALID");
		}
		if (value4 < -5 || value4 > 5)
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion delta out of range (-5..5)", "E_PAIR_DELTA_INVALID");
		}
		string text3 = BuildPairKey(npcId, text);
		if (!state.Social.PairEmotions.TryGetValue(text3, out NpcPairEmotionEntry value5))
		{
			value5 = new NpcPairEmotionEntry();
			state.Social.PairEmotions[text3] = value5;
		}
		string text4 = $"pair_emotion:{state.Calendar.Day}:{text3}:{text2}:";
		int num = SumSignedDeltaFacts(state, text4);
		if (Math.Abs(num + value4) > 15)
		{
			return NpcIntentResolveResult.Rejected("adjust_npc_pair_emotion daily axis cap exceeded", "E_PAIR_DAILY_CAP");
		}
		value5.EmotionAxes.TryGetValue(text2, out var value6);
		value5.EmotionAxes[text2] = Math.Clamp(value6 + value4, 0, 100);
		value5.LastInteractionDay = state.Calendar.Day;
		value5.Familiarity = Math.Clamp(value5.Familiarity + 1, 0, 100);
		NpcPairEmotionEntry npcPairEmotionEntry = value5;
		int affinity = value5.Affinity;
		bool flag;
		switch (text2)
		{
		case "friendship":
		case "trust":
		case "admiration":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		npcPairEmotionEntry.Affinity = Math.Clamp(affinity + (flag ? value4 : 0), -100, 100);
		NpcPairEmotionEntry npcPairEmotionEntry2 = value5;
		int tension = value5.Tension;
		switch (text2)
		{
		case "anger":
		case "jealousy":
		case "envy":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		npcPairEmotionEntry2.Tension = Math.Clamp(tension + (flag ? Math.Max(value4, 0) : 0), 0, 100);
		value5.Avoidance = Math.Clamp(value5.Avoidance + ((text2 == "anger" && value4 > 0) ? value4 : 0), 0, 100);
		MarkIntentProcessed(state, intentId, npcId, "adjust_npc_pair_emotion");
		state.Facts.Facts[$"{text4}{value4}:{intentId}"] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "npc_command"
		};
		state.Telemetry.Daily.WorldMutations++;
		state.Telemetry.Daily.PairEmotionUpdates++;
		IncrementCounter(state.Telemetry.Daily.PairEmotionUpdatesByAxis, text2);
		return NpcIntentResolveResult.Applied(intentId, "adjust_npc_pair_emotion", text3, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveRecordSocialIncident(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("target_npc", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_social_incident missing target_npc", "E_SOCIAL_TARGET_INVALID");
		}
		if (!args.TryGetProperty("summary", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("record_social_incident missing summary", "E_SOCIAL_SUMMARY_INVALID");
		}
		if (HasUnexpectedArgs(args, "target_npc", "summary", "visibility", "location", "tags"))
		{
			return NpcIntentResolveResult.Rejected("record_social_incident contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		string text = (value.GetString() ?? string.Empty).Trim();
		string text2 = (value2.GetString() ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return NpcIntentResolveResult.Rejected("record_social_incident requires non-empty target_npc and summary", "E_SOCIAL_SUMMARY_INVALID");
		}
		string text3 = ((args.TryGetProperty("location", out var value3) && value3.ValueKind == JsonValueKind.String) ? (value3.GetString() ?? string.Empty).Trim() : "Town");
		string text4 = ((args.TryGetProperty("visibility", out var value4) && value4.ValueKind == JsonValueKind.String) ? (value4.GetString() ?? string.Empty).Trim() : "local");
		state.TownMemory.Events.Add(new TownMemoryEvent
		{
			EventId = "social_incident:" + intentId,
			Kind = "social",
			Summary = text2,
			Location = (string.IsNullOrWhiteSpace(text3) ? "Town" : text3),
			Day = state.Calendar.Day,
			Severity = 2,
			Visibility = (string.IsNullOrWhiteSpace(text4) ? "local" : text4),
			SourceNpc = npcId,
			Tags = new string[3]
			{
				"social",
				"npc_autonomy",
				NormalizeTargetToken(text)
			}
		});
		MarkIntentProcessed(state, intentId, npcId, "record_social_incident");
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "record_social_incident", text, fallbackUsed: false, null);
	}

	private static NpcIntentResolveResult ResolveSetNpcPairFlag(SaveState state, string npcId, string intentId, JsonElement args)
	{
		if (!args.TryGetProperty("target_npc", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("set_npc_pair_flag missing target_npc", "E_PAIR_TARGET_INVALID");
		}
		if (!args.TryGetProperty("flag", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return NpcIntentResolveResult.Rejected("set_npc_pair_flag missing flag", "E_PAIR_FLAG_INVALID");
		}
		if (HasUnexpectedArgs(args, "target_npc", "flag", "enabled"))
		{
			return NpcIntentResolveResult.Rejected("set_npc_pair_flag contains unexpected argument fields", "E_ARGUMENTS_UNEXPECTED");
		}
		string text = (value.GetString() ?? string.Empty).Trim();
		string flag = (value2.GetString() ?? string.Empty).Trim().ToLowerInvariant();
		bool flag2 = !args.TryGetProperty("enabled", out var value3) || value3.ValueKind != JsonValueKind.False;
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(flag))
		{
			return NpcIntentResolveResult.Rejected("set_npc_pair_flag requires target_npc and flag", "E_PAIR_FLAG_INVALID");
		}
		string text2 = BuildPairKey(npcId, text);
		if (!state.Social.PairEmotions.TryGetValue(text2, out NpcPairEmotionEntry value4))
		{
			value4 = new NpcPairEmotionEntry();
			state.Social.PairEmotions[text2] = value4;
		}
		value4.ActiveFlags.RemoveAll((string existing) => existing.Equals(flag, StringComparison.OrdinalIgnoreCase));
		if (flag2)
		{
			value4.ActiveFlags.Add(flag);
		}
		value4.LastInteractionDay = state.Calendar.Day;
		MarkIntentProcessed(state, intentId, npcId, "set_npc_pair_flag");
		state.Telemetry.Daily.WorldMutations++;
		return NpcIntentResolveResult.Applied(intentId, "set_npc_pair_flag", text2, fallbackUsed: false, null);
	}

	private static void IncrementCounter(Dictionary<string, int> counters, string key)
	{
		if (counters != null)
		{
			string key2 = (string.IsNullOrWhiteSpace(key) ? "(unknown)" : key.Trim().ToLowerInvariant());
			counters.TryGetValue(key2, out var value);
			counters[key2] = value + 1;
		}
	}

	private static bool HasUnexpectedArgs(JsonElement args, params string[] allowedKeys)
	{
		HashSet<string> hashSet = new HashSet<string>(allowedKeys, StringComparer.OrdinalIgnoreCase);
		foreach (JsonProperty item in args.EnumerateObject())
		{
			if (hashSet.Contains(item.Name))
			{
				continue;
			}
			return true;
		}
		return false;
	}

	private static int CountFactKeysWithPrefix(SaveState state, string prefix)
	{
		return Enumerable.Count(state.Facts.Facts.Keys, (string k) => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
	}

	private static bool HasFactKeyWithPrefix(SaveState state, string prefix)
	{
		return state.Facts.Facts.Keys.Any((string k) => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
	}

	private static int SumSignedDeltaFacts(SaveState state, string prefix)
	{
		int num = 0;
		foreach (string key in state.Facts.Facts.Keys)
		{
			if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				string text = key;
				int length = prefix.Length;
				string text2 = text.Substring(length, text.Length - length);
				int num2 = text2.IndexOf(':');
				string s = ((num2 < 0) ? text2 : text2.Substring(0, num2));
				if (int.TryParse(s, out var result))
				{
					num += result;
				}
			}
		}
		return num;
	}

	private static string BuildPairKey(string npcIdA, string npcIdB)
	{
		string text = (npcIdA ?? string.Empty).Trim().ToLowerInvariant();
		string text2 = (npcIdB ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
		{
			return string.Empty;
		}
		return (string.Compare(text, text2, StringComparison.OrdinalIgnoreCase) <= 0) ? (text + "|" + text2) : (text2 + "|" + text);
	}

	private static string NormalizeTargetToken(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return "unknown";
		}
		string text = value.Trim().ToLowerInvariant();
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		string text2 = text;
		foreach (char c in text2)
		{
			stringBuilder.Append(char.IsLetterOrDigit(c) ? c : '_');
		}
		return stringBuilder.ToString().Trim('_');
	}

	private bool TryResolveEmbeddedMessageQuestPayload(SaveState state, JsonElement root, out NpcIntentResolveResult result, string? npcIdOverride = null)
	{
		result = NpcIntentResolveResult.None;
		if (!root.TryGetProperty("npc_id", out var value) || value.ValueKind != JsonValueKind.String)
		{
			return false;
		}
		if (!root.TryGetProperty("message", out var value2) || value2.ValueKind != JsonValueKind.String)
		{
			return false;
		}
		string npcId = value.GetString() ?? "unknown";
		string message = value2.GetString() ?? string.Empty;
		if (!TryExtractEmbeddedJsonObject(message, out string json))
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			JsonElement rootElement = jsonDocument.RootElement;
			if (!rootElement.TryGetProperty("template_id", out var value3) || value3.ValueKind != JsonValueKind.String)
			{
				return false;
			}
			if (!rootElement.TryGetProperty("target", out var value4) || value4.ValueKind != JsonValueKind.String)
			{
				return false;
			}
			if (!rootElement.TryGetProperty("urgency", out var value5) || value5.ValueKind != JsonValueKind.String)
			{
				return false;
			}
			string text = (value3.GetString() ?? string.Empty).Trim();
			string text2 = (value4.GetString() ?? string.Empty).Trim();
			string text3 = (value5.GetString() ?? string.Empty).Trim();
			if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2) || string.IsNullOrWhiteSpace(text3))
			{
				return false;
			}
			string intentId = BuildSyntheticIntentId(npcId, "propose_quest", text, text2, text3);
			JsonElement envelope = BuildEnvelopeFromSynthetic(npcId, intentId, "propose_quest", new Dictionary<string, object>
			{
				["template_id"] = text,
				["target"] = text2,
				["urgency"] = text3
			});
			result = ResolveEnvelope(state, envelope, npcIdOverride);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool TryExtractEmbeddedJsonObject(string message, out string json)
	{
		json = string.Empty;
		if (string.IsNullOrWhiteSpace(message))
		{
			return false;
		}
		string text = message.Trim();
		int num = text.IndexOf('{');
		if (num < 0)
		{
			return false;
		}
		string text2 = text;
		int num2 = num;
		string text3 = text2.Substring(num2, text2.Length - num2).Trim();
		if (!text3.StartsWith("{", StringComparison.Ordinal) || !text3.EndsWith("}", StringComparison.Ordinal))
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(text3);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			json = text3;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static string BuildSyntheticIntentId(string npcId, string command, params string[] parts)
	{
		StringBuilder stringBuilder = new StringBuilder().Append((npcId ?? "unknown").Trim().ToLowerInvariant()).Append('|').Append((command ?? "unknown").Trim().ToLowerInvariant());
		foreach (string text in parts)
		{
			stringBuilder.Append('|').Append((text ?? string.Empty).Trim().ToLowerInvariant());
		}
		byte[] inArray = SHA256.HashData(Encoding.UTF8.GetBytes(stringBuilder.ToString()));
		string text2 = Convert.ToHexString(inArray).ToLowerInvariant();
		return "synth_" + text2.Substring(0, 24);
	}

	private static bool TryRepairTemplateId(string rawTemplateId, out string repaired)
	{
		repaired = rawTemplateId;
		string text = (rawTemplateId ?? string.Empty).Trim().ToLowerInvariant();
		if (AllowedTemplates.Contains(text))
		{
			repaired = text;
			return true;
		}
		if (!text.StartsWith("quest_", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (text.Contains("gather", StringComparison.OrdinalIgnoreCase))
		{
			repaired = "gather_crop";
			return true;
		}
		if (text.Contains("deliver", StringComparison.OrdinalIgnoreCase))
		{
			repaired = "deliver_item";
			return true;
		}
		if (text.Contains("mine", StringComparison.OrdinalIgnoreCase))
		{
			repaired = "mine_resource";
			return true;
		}
		if (text.Contains("social", StringComparison.OrdinalIgnoreCase) || text.Contains("visit", StringComparison.OrdinalIgnoreCase))
		{
			repaired = "social_visit";
			return true;
		}
		return false;
	}

	private static JsonElement BuildEnvelopeFromSynthetic(string npcId, string intentId, string commandName, Dictionary<string, object?> args)
	{
		Dictionary<string, object> value = new Dictionary<string, object>
		{
			["intent_id"] = intentId,
			["npc_id"] = npcId,
			["command"] = commandName,
			["arguments"] = args
		};
		string json = JsonSerializer.Serialize(value);
		return JsonDocument.Parse(json).RootElement.Clone();
	}

	private static void MarkIntentProcessed(SaveState state, string intentId, string npcId, string command)
	{
		state.Facts.ProcessedIntents[intentId] = new ProcessedIntentValue
		{
			Day = state.Calendar.Day,
			NpcId = npcId,
			Command = command,
			Status = "applied"
		};
	}

	private static JsonElement BuildEnvelopeFromLegacy(string npcId, string commandName, JsonElement args)
	{
		string value = Guid.NewGuid().ToString("N");
		JsonValueKind valueKind = args.ValueKind;
		if (1 == 0)
		{
		}
		string json = valueKind switch
		{
			JsonValueKind.String => args.GetString() ?? "{}", 
			JsonValueKind.Object => args.GetRawText(), 
			_ => "{}", 
		};
		if (1 == 0)
		{
		}
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		Dictionary<string, object> value2 = new Dictionary<string, object>
		{
			["intent_id"] = value,
			["npc_id"] = npcId,
			["command"] = commandName,
			["arguments"] = JsonSerializer.Deserialize<object>(jsonDocument.RootElement.GetRawText())
		};
		string json2 = JsonSerializer.Serialize(value2);
		return JsonDocument.Parse(json2).RootElement.Clone();
	}
}
