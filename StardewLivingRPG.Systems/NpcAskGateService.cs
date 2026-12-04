using System;
using System.Linq;
using StardewLivingRPG.Config;
using StardewLivingRPG.State;

namespace StardewLivingRPG.Systems;

public sealed class NpcAskGateService
{
	public NpcAskGateResult Evaluate(SaveState state, string npcName, NpcVerbalProfile profile, int heartLevel, string askTopic, int timeOfDay, bool isRaining)
	{
		string topic = NormalizeTopic(askTopic);
		int num = 0;
		int npcReputation = GetNpcReputation(state, npcName);
		int num2 = num;
		if (1 == 0)
		{
		}
		int num3;
		if (heartLevel >= 5)
		{
			num3 = ((heartLevel < 8) ? 2 : 3);
		}
		else
		{
			num3 = ((heartLevel >= 3) ? 1 : (-1));
		}
		if (1 == 0)
		{
		}
		num = num2 + num3;
		int num4 = num;
		if (1 == 0)
		{
		}
		if (npcReputation <= -15)
		{
			num3 = ((npcReputation > -40) ? (-1) : (-2));
		}
		else
		{
			num3 = ((npcReputation >= 50) ? 2 : ((npcReputation >= 20) ? 1 : 0));
		}
		if (1 == 0)
		{
		}
		num = num4 + num3;
		int num5 = num;
		if (1 == 0)
		{
		}
		num3 = profile switch
		{
			NpcVerbalProfile.Traditionalist => 1, 
			NpcVerbalProfile.Enthusiast => 1, 
			NpcVerbalProfile.Recluse => -1, 
			_ => 0, 
		};
		if (1 == 0)
		{
		}
		num = num5 + num3;
		if (heartLevel <= 2 && npcReputation <= -15)
		{
			num -= 2;
		}
		else if (heartLevel >= 6 && npcReputation >= 20)
		{
			num++;
		}
		int num6 = num;
		if (1 == 0)
		{
		}
		num3 = topic switch
		{
			"manual_market" => -1, 
			"manual_interest" => 0, 
			"manual_relationship" => 1, 
			"manual_rumor" => 0, 
			_ => 0, 
		};
		if (1 == 0)
		{
		}
		num = num6 + num3;
		int num7 = num;
		if (1 == 0)
		{
		}
		switch (profile)
		{
		case NpcVerbalProfile.Professional:
			switch (topic)
			{
			case "manual_market":
				break;
			case "manual_relationship":
				goto IL_02f0;
			case "manual_rumor":
				goto IL_02f5;
			default:
				goto IL_033c;
			}
			num3 = 2;
			break;
		case NpcVerbalProfile.Traditionalist:
			switch (topic)
			{
			case "manual_relationship":
				break;
			case "manual_interest":
				goto IL_02ff;
			case "manual_rumor":
				goto IL_0304;
			default:
				goto IL_033c;
			}
			num3 = 1;
			break;
		case NpcVerbalProfile.Intellectual:
			switch (topic)
			{
			case "manual_interest":
				break;
			case "manual_market":
				goto IL_030e;
			case "manual_rumor":
				goto IL_0313;
			default:
				goto IL_033c;
			}
			num3 = 1;
			break;
		case NpcVerbalProfile.Enthusiast:
			switch (topic)
			{
			case "manual_relationship":
				break;
			case "manual_interest":
				goto IL_031d;
			case "manual_market":
				goto IL_0322;
			case "manual_rumor":
				goto IL_0327;
			default:
				goto IL_033c;
			}
			num3 = 1;
			break;
		case NpcVerbalProfile.Recluse:
			switch (topic)
			{
			case "manual_relationship":
				break;
			case "manual_interest":
				goto IL_0332;
			case "manual_rumor":
				goto IL_0337;
			default:
				goto IL_033c;
			}
			num3 = -2;
			break;
		default:
			goto IL_033c;
			IL_0337:
			num3 = -1;
			break;
			IL_0332:
			num3 = -1;
			break;
			IL_0327:
			num3 = 1;
			break;
			IL_0322:
			num3 = 1;
			break;
			IL_031d:
			num3 = 1;
			break;
			IL_033c:
			num3 = 0;
			break;
			IL_0313:
			num3 = 1;
			break;
			IL_030e:
			num3 = 1;
			break;
			IL_02f5:
			num3 = 0;
			break;
			IL_0304:
			num3 = 1;
			break;
			IL_02ff:
			num3 = 1;
			break;
			IL_02f0:
			num3 = -1;
			break;
		}
		if (1 == 0)
		{
		}
		num = num7 + num3;
		if (timeOfDay >= 2200 || timeOfDay < 700)
		{
			num -= 2;
		}
		if (isRaining && topic == "manual_market")
		{
			num--;
		}
		num += GetDayOfWeekContextScore(state.Calendar.Day, topic, profile);
		if (state.NpcMemory.Profiles.TryGetValue(npcName, out NpcMemoryProfile value))
		{
			int num8 = Enumerable.Count(value.RecentTurns, (NpcMemoryTurn t) => t.Day >= state.Calendar.Day - 1 && t.Tags.Any((string tag) => TopicTagMatches(tag, topic)));
			if (num8 >= 2)
			{
				num -= 2;
			}
			int num9 = Enumerable.Count(value.RecentTurns, (NpcMemoryTurn t) => t.Day >= state.Calendar.Day - 3);
			if (num9 >= 4)
			{
				num++;
			}
			else if (num9 == 0 && heartLevel <= 2)
			{
				num--;
			}
		}
		if (heartLevel >= 8 && npcReputation <= -15 && num < 0)
		{
			num = 0;
		}
		if (num >= 2)
		{
			return new NpcAskGateResult
			{
				Decision = NpcAskDecision.Accept,
				ReasonCode = "ACCEPT",
				PlayerFacingMessage = string.Empty
			};
		}
		if (num >= 0)
		{
			return new NpcAskGateResult
			{
				Decision = NpcAskDecision.Defer,
				ReasonCode = "DEFER_CONTEXT",
				PlayerFacingMessage = BuildDeferMessage(profile, topic, npcName, state.Calendar.Day)
			};
		}
		return new NpcAskGateResult
		{
			Decision = NpcAskDecision.Reject,
			ReasonCode = "REJECT_CONTEXT",
			PlayerFacingMessage = BuildRejectMessage(profile, topic, npcName, state.Calendar.Day)
		};
	}

	private static int GetNpcReputation(SaveState state, string npcName)
	{
		if (string.IsNullOrWhiteSpace(npcName))
		{
			return 0;
		}
		if (state.Social.NpcReputation.TryGetValue(npcName, out var value))
		{
			return Math.Clamp(value, -100, 100);
		}
		string key = npcName.Trim().ToLowerInvariant();
		if (state.Social.NpcReputation.TryGetValue(key, out var value2))
		{
			return Math.Clamp(value2, -100, 100);
		}
		return 0;
	}

	private static string NormalizeTopic(string topic)
	{
		string text = (topic ?? string.Empty).Trim().ToLowerInvariant();
		if (1 == 0)
		{
		}
		string result = text switch
		{
			"manual_relationship" => text, 
			"manual_interest" => text, 
			"manual_market" => text, 
			"manual_rumor" => text, 
			_ => "manual_relationship", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static bool TopicTagMatches(string tag, string topic)
	{
		string text = (tag ?? string.Empty).Trim().ToLowerInvariant();
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		if (1 == 0)
		{
		}
		bool result = topic switch
		{
			"manual_relationship" => text.Contains("friend", StringComparison.Ordinal) || text.Contains("trust", StringComparison.Ordinal) || text.Contains("relationship", StringComparison.Ordinal), 
			"manual_interest" => text.Contains("group", StringComparison.Ordinal) || text.Contains("community", StringComparison.Ordinal) || text.Contains("town", StringComparison.Ordinal), 
			"manual_market" => text.Contains("market", StringComparison.Ordinal) || text.Contains("price", StringComparison.Ordinal) || text.Contains("crop", StringComparison.Ordinal), 
			"manual_rumor" => text.Contains("rumor", StringComparison.Ordinal) || text.Contains("rumour", StringComparison.Ordinal) || text.Contains("gossip", StringComparison.Ordinal) || text.Contains("whisper", StringComparison.Ordinal) || text.Contains("heard", StringComparison.Ordinal), 
			_ => false, 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static int GetDayOfWeekContextScore(int day, string topic, NpcVerbalProfile profile)
	{
		string text = ResolveDayOfWeek(day);
		bool flag = topic == "manual_market";
		bool flag2 = flag;
		if (flag2)
		{
			bool flag3 = ((text == "Fri" || text == "Sat") ? true : false);
			flag2 = flag3;
		}
		if (flag2)
		{
			return -1;
		}
		bool flag4 = topic == "manual_relationship";
		bool flag5 = flag4;
		if (flag5)
		{
			bool flag3 = ((text == "Sun" || text == "Mon") ? true : false);
			flag5 = flag3;
		}
		if (flag5)
		{
			return 1;
		}
		bool flag6 = topic == "manual_rumor";
		bool flag7 = flag6;
		if (flag7)
		{
			bool flag3 = ((text == "Fri" || text == "Sat") ? true : false);
			flag7 = flag3;
		}
		if (flag7)
		{
			return 1;
		}
		if (profile == NpcVerbalProfile.Recluse && text == "Fri")
		{
			return -1;
		}
		return 0;
	}

	private static string ResolveDayOfWeek(int day)
	{
		int num = ((Math.Max(1, day) - 1) % 7 + 7) % 7;
		if (1 == 0)
		{
		}
		string result = num switch
		{
			0 => "Mon", 
			1 => "Tue", 
			2 => "Wed", 
			3 => "Thu", 
			4 => "Fri", 
			5 => "Sat", 
			_ => "Sun", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static string BuildRejectMessage(NpcVerbalProfile profile, string topic, string npcName, int day)
	{
		if (1 == 0)
		{
		}
		string[] array = profile switch
		{
			NpcVerbalProfile.Professional => new string[2] { "Let's leave that for now. I need to focus on today's work.", "I cannot take that on right now. Timing is too tight." }, 
			NpcVerbalProfile.Traditionalist => new string[2] { "Not right now, friend. Let's pick this up another time.", "Best leave that be for today, alright?" }, 
			NpcVerbalProfile.Intellectual => new string[2] { "I do not think this is the right moment for that discussion.", "I would prefer not to proceed with that at this time." }, 
			NpcVerbalProfile.Enthusiast => (!(topic == "manual_market")) ? ((!(topic == "manual_rumor")) ? new string[2] { "Maybe not right this second.", "I cannot do that right now, sorry!" } : new string[2] { "Not out loud right now. Too many ears nearby.", "Maybe later. I don't want to stir the whole room." }) : new string[2] { "Ah, not now! Too many moving pieces at once.", "Not this second. The market is all over the place!" }, 
			NpcVerbalProfile.Recluse => new string[2] { "...No. Not now.", "Busy. Ask someone else." }, 
			_ => new string[1] { "Not right now." }, 
		};
		if (1 == 0)
		{
		}
		string[] options = array;
		return SelectTemplate(options, npcName, day, topic);
	}

	private static string BuildDeferMessage(NpcVerbalProfile profile, string topic, string npcName, int day)
	{
		if (1 == 0)
		{
		}
		string[] array = profile switch
		{
			NpcVerbalProfile.Professional => (!(topic == "manual_market")) ? ((!(topic == "manual_rumor")) ? new string[2] { "Give me a little time, then ask again.", "Not yet. Come back once I finish this round." } : new string[2] { "Not here. Ask me again when things are quieter.", "Later. I would rather not spread half-heard talk in public." }) : new string[2] { "I can review that in a bit. Catch me later today.", "Give me a little time to check the numbers first." }, 
			NpcVerbalProfile.Traditionalist => new string[2] { "Maybe later today, once things settle down.", "Later on, once chores ease up, alright?" }, 
			NpcVerbalProfile.Intellectual => new string[2] { "Let us revisit that shortly, when I can consider it properly.", "Allow me a bit of time to think before we continue." }, 
			NpcVerbalProfile.Enthusiast => new string[2] { "Give me a little bit, then ask me again!", "Soon! I just need a moment to sort things out." }, 
			NpcVerbalProfile.Recluse => new string[2] { "...Later. Not now.", "Later. Maybe." }, 
			_ => new string[1] { "Ask again a little later." }, 
		};
		if (1 == 0)
		{
		}
		string[] options = array;
		return SelectTemplate(options, npcName, day, topic);
	}

	private static string SelectTemplate(string[] options, string npcName, int day, string topic)
	{
		if (options == null || options.Length == 0)
		{
			return string.Empty;
		}
		if (options.Length == 1)
		{
			return options[0];
		}
		string text = $"{npcName}|{day}|{topic}";
		int num = 17;
		string text2 = text;
		foreach (char c in text2)
		{
			num = num * 31 + char.ToLowerInvariant(c);
		}
		int num2 = Math.Abs(num) % options.Length;
		return options[num2];
	}
}
