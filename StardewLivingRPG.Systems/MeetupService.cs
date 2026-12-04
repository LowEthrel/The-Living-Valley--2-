using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Netcode;
using StardewLivingRPG.State;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Network;

namespace StardewLivingRPG.Systems;

public sealed class MeetupService
{
	private sealed record MeetupPlace(string Key, string Label, string[] Aliases, string LocationName, Point Tile, string DoorTarget = "", int OpenTime = 0);

	public const int EarliestMeetTime = 800;

	public const int LatestMeetTime = 2200;

	public const int MinLeadMinutesToday = 60;

	public const int MaxDaysAhead = 7;

	public const int MinHearts = 2;

	public const int MaxScheduledPerDay = 3;

	public const int KeptReputationBump = 2;

	private const string HomePlacePrefix = "home:";

	private static readonly MeetupPlace[] Places = new MeetupPlace[11]
	{
		new MeetupPlace("saloon", "the saloon", new string[2] { "saloon", "stardrop" }, "Saloon", new Point(16, 21), "", 1200),
		new MeetupPlace("town_square", "the town square", new string[5] { "town square", "square", "plaza", "town center", "town centre" }, "Town", new Point(40, 62)),
		new MeetupPlace("river", "the river", new string[3] { "river", "riverside", "riverbank" }, "Town", new Point(68, 58)),
		new MeetupPlace("beach", "the beach", new string[3] { "beach", "seaside", "shore" }, "Beach", new Point(40, 22)),
		new MeetupPlace("mountain_lake", "the mountain lake", new string[4] { "mountain lake", "lake", "mountains", "mountain" }, "Mountain", new Point(47, 25)),
		new MeetupPlace("community_center", "the community center", new string[2] { "community center", "community centre" }, "Town", Point.Zero, "CommunityCenter"),
		new MeetupPlace("pierres", "Pierre's shop", new string[4] { "pierre's", "pierres", "general store", "seed shop" }, "Town", Point.Zero, "SeedShop"),
		new MeetupPlace("clinic", "the clinic", new string[2] { "clinic", "hospital" }, "Town", Point.Zero, "Hospital"),
		new MeetupPlace("blacksmith", "the blacksmith", new string[2] { "blacksmith", "clint's" }, "Town", Point.Zero, "Blacksmith"),
		new MeetupPlace("museum", "the museum", new string[2] { "museum", "library" }, "Town", Point.Zero, "ArchaeologyHouse"),
		new MeetupPlace("ranch", "Marnie's ranch", new string[3] { "marnie's ranch", "ranch", "marnie's" }, "Forest", Point.Zero, "AnimalShop")
	};

	public static readonly string PromptPlaceKeys = string.Join(", ", Places.Select((MeetupPlace place) => place.Key)) + ", home, <villager>_home";

	private static readonly Regex TwelveHourTimeRegex = new Regex("\\b(1[0-2]|0?[1-9])(?::([0-5]\\d))?\\s*(a\\.?m\\.?|p\\.?m\\.?)(?![a-z])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly Regex TwentyFourHourTimeRegex = new Regex("\\b([01]?\\d|2[0-3]):([0-5]\\d)\\b", RegexOptions.CultureInvariant);

	private static readonly Regex NoonRegex = new Regex("\\b(noon|midday)\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly Regex BareHourRegex = new Regex("\\b(?:(?:at|around|about|by)\\s+(1[0-2]|[1-9])(?!\\s*(?:[:.]?\\d|st\\b|nd\\b|rd\\b|th\\b|days?\\b|hours?\\b|minutes?\\b|a\\.?m|p\\.?m))|(1[0-2]|[1-9])\\s*o'?clock)\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly Regex TomorrowRegex = new Regex("\\btomorrow\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly Regex TodayRegex = new Regex("\\b(today|tonight|this (morning|afternoon|evening))\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	private static readonly string[] NumberWords = new string[7] { "one", "two", "three", "four", "five", "six", "seven" };

	private static readonly string[] SeasonNames = new string[4] { "spring", "summer", "fall", "winter" };

	private static readonly string[] WeekdayNames = new string[7] { "sunday", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday" };

	private static readonly Regex DayAfterTomorrowRegex = new Regex("\\bday after tomorrow\\b", RegexOptions.CultureInvariant);

	private static readonly Regex InDaysRegex = new Regex("\\bin (\\d{1,2}|one|two|three|four|five|six|seven) days?\\b", RegexOptions.CultureInvariant);

	private static readonly Regex SeasonDayRegex = new Regex("\\b(spring|summer|fall|autumn|winter) (\\d{1,2})(?:st|nd|rd|th)?\\b", RegexOptions.CultureInvariant);

	private static readonly Regex DayOfMonthRegex = new Regex("\\bday (\\d{1,2})\\b|\\b(\\d{1,2})(?:st|nd|rd|th)\\b", RegexOptions.CultureInvariant);

	private static readonly Regex VagueDayRegex = new Regex("\\b(next week|this week|later this week|weekend|next month|next season|someday|some day|sometime|one of these days)\\b", RegexOptions.CultureInvariant);

	private static readonly Regex BareNumberRegex = new Regex("^\\s*\\d{1,2}\\s*$", RegexOptions.CultureInvariant);

	private static readonly Regex WeekdayRegex = new Regex("\\b(next )?(sunday|monday|tuesday|wednesday|thursday|friday|saturday)\\b", RegexOptions.CultureInvariant);

	private readonly NpcMemoryService _npcMemoryService;

	private readonly NpcWalkabilityService _walkabilityService;

	private readonly WorldTopologyService _worldTopologyService;

	private readonly Func<string, NPC?> _resolveNpc;

	public MeetupService(NpcMemoryService npcMemoryService, NpcWalkabilityService walkabilityService, WorldTopologyService worldTopologyService, Func<string, NPC?> resolveNpc)
	{
		_npcMemoryService = npcMemoryService;
		_walkabilityService = walkabilityService;
		_worldTopologyService = worldTopologyService;
		_resolveNpc = resolveNpc;
	}

	public bool TryParsePlace(string? text, string npcName, bool spokenByNpc, out string placeKey)
	{
		placeKey = string.Empty;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string input = NormalizeText(text);
		int bestIndex = int.MaxValue;
		int bestLength = 0;
		string bestKey = string.Empty;
		MeetupPlace[] places = Places;
		foreach (MeetupPlace meetupPlace in places)
		{
			string[] aliases = meetupPlace.Aliases;
			foreach (string str in aliases)
			{
				Match match = Regex.Match(input, "\\b" + Regex.Escape(str) + "(?![a-z])", RegexOptions.CultureInvariant);
				if (match.Success)
				{
					Consider(match.Index, match.Length, meetupPlace.Key);
				}
			}
		}
		Match match2 = Regex.Match(input, spokenByNpc ? "\\bmy (place|house|home|cottage|cabin|trailer|room)\\b" : "\\byour (place|house|home|cottage|cabin|trailer)\\b", RegexOptions.CultureInvariant);
		if (match2.Success)
		{
			Consider(match2.Index, match2.Length, "home:" + npcName);
		}
		foreach (Match possessive in Regex.Matches(input, "\\b([a-z]+)'s\\b", RegexOptions.CultureInvariant))
		{
			string value = possessive.Groups[1].Value;
			if (!Places.Any((MeetupPlace place) => place.Aliases.Contains(possessive.Value, StringComparer.Ordinal)))
			{
				NPC val = _resolveNpc(value);
				if (val != null)
				{
					Consider(possessive.Index, possessive.Length, "home:" + ((Character)val).Name);
				}
			}
		}
		placeKey = bestKey;
		return placeKey.Length > 0;
		void Consider(int index, int length, string key)
		{
			if (index >= 0 && index <= bestIndex && (index != bestIndex || length > bestLength))
			{
				bestIndex = index;
				bestLength = length;
				bestKey = key;
			}
		}
	}

	public bool TryNormalizePlaceArgument(string? place, string npcName, out string placeKey)
	{
		placeKey = string.Empty;
		string value = NormalizeText(place ?? string.Empty).Trim().Replace(' ', '_');
		if (value.Length == 0)
		{
			return false;
		}
		bool flag;
		switch (value)
		{
		case "home":
		case "my_home":
		case "my_place":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			placeKey = "home:" + npcName;
			return true;
		}
		string text;
		if (!value.StartsWith("home:", StringComparison.Ordinal))
		{
			if (!value.EndsWith("_home", StringComparison.Ordinal))
			{
				text = string.Empty;
			}
			else
			{
				string text2 = value;
				text = text2.Substring(0, text2.Length - 5);
			}
		}
		else
		{
			string text2 = value;
			int length = "home:".Length;
			text = text2.Substring(length, text2.Length - length);
		}
		string text3 = text;
		if (text3.Length > 0)
		{
			NPC val = _resolveNpc(text3);
			if (val != null)
			{
				placeKey = "home:" + ((Character)val).Name;
				return true;
			}
		}
		MeetupPlace meetupPlace = Places.FirstOrDefault((MeetupPlace candidate) => string.Equals(candidate.Key, value, StringComparison.Ordinal));
		if ((object)meetupPlace != null)
		{
			placeKey = meetupPlace.Key;
			return true;
		}
		return TryParsePlace(place, npcName, spokenByNpc: true, out placeKey);
	}

	public static bool TryParseTime(string? text, out int time)
	{
		time = 0;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		Match match = TwelveHourTimeRegex.Match(text);
		Match match2 = TwentyFourHourTimeRegex.Match(text);
		int num;
		int num2;
		if (match.Success)
		{
			num = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) % 12;
			num2 = (match.Groups[2].Success ? int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : 0);
			if (match.Groups[3].Value.StartsWith("p", StringComparison.OrdinalIgnoreCase))
			{
				num += 12;
			}
		}
		else if (match2.Success)
		{
			num = int.Parse(match2.Groups[1].Value, CultureInfo.InvariantCulture);
			num2 = int.Parse(match2.Groups[2].Value, CultureInfo.InvariantCulture);
		}
		else if (NoonRegex.IsMatch(text))
		{
			num = 12;
			num2 = 0;
		}
		else
		{
			Match match3 = BareHourRegex.Match(text);
			if (match3 == null || !match3.Success)
			{
				return false;
			}
			num = int.Parse(match3.Groups[1].Success ? match3.Groups[1].Value : match3.Groups[2].Value, CultureInfo.InvariantCulture);
			if (num <= 7)
			{
				num += 12;
			}
			num2 = 0;
		}
		time = num * 100 + num2 / 10 * 10;
		return true;
	}

	public static int ResolveDayOffset(string? text, int time)
	{
		if (TryParseDayOffset(text, time, out var offset))
		{
			return offset;
		}
		return (time < Utility.ModifyTime(Game1.timeOfDay, 60)) ? 1 : 0;
	}

	public static bool TryParseDayOffset(string? text, int time, out int offset)
	{
		offset = 0;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		string text2 = text.ToLowerInvariant();
		SDate val = SDate.Now();
		if (DayAfterTomorrowRegex.IsMatch(text2))
		{
			offset = 2;
			return true;
		}
		Match match = InDaysRegex.Match(text2);
		if (match.Success)
		{
			string value = match.Groups[1].Value;
			offset = (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var result) ? result : (Array.IndexOf(NumberWords, value) + 1));
			return offset > 0;
		}
		Match match2 = SeasonDayRegex.Match(text2);
		if (match2.Success && TryReadDayOfMonth(match2.Groups[2].Value, out var day))
		{
			int num = Array.IndexOf(SeasonNames, (match2.Groups[1].Value == "autumn") ? "fall" : match2.Groups[1].Value);
			offset = num * 28 + day - (val.SeasonIndex * 28 + val.Day);
			if (offset < 0)
			{
				offset += 112;
			}
			return true;
		}
		Match match3 = DayOfMonthRegex.Match(text2);
		string text3;
		if (match3.Success)
		{
			text3 = (match3.Groups[1].Success ? match3.Groups[1].Value : match3.Groups[2].Value);
		}
		else
		{
			text3 = text2.Trim();
		}
		if ((match3.Success || BareNumberRegex.IsMatch(text2)) && TryReadDayOfMonth(text3, out var day2))
		{
			offset = day2 - val.Day;
			if (offset < 0)
			{
				offset += 28;
			}
			return true;
		}
		Match match4 = WeekdayRegex.Match(text2);
		if (match4.Success)
		{
			DayOfWeek dayOfWeek = (DayOfWeek)Array.IndexOf(WeekdayNames, match4.Groups[2].Value);
			offset = (dayOfWeek - val.DayOfWeek + 7) % 7;
			if (offset == 0 && (match4.Groups[1].Success || time < Utility.ModifyTime(Game1.timeOfDay, 60)))
			{
				offset = 7;
			}
			return true;
		}
		if (TomorrowRegex.IsMatch(text2))
		{
			offset = 1;
			return true;
		}
		return TodayRegex.IsMatch(text2);
	}

	public static bool MentionsVagueDay(string? text)
	{
		return !string.IsNullOrWhiteSpace(text) && VagueDayRegex.IsMatch(text.ToLowerInvariant());
	}

	public static string DescribeDayOffset(int offset)
	{
		if (1 == 0)
		{
		}
		string result = offset switch
		{
			0 => "today", 
			1 => "tomorrow", 
			_ => $"in {offset} days", 
		};
		if (1 == 0)
		{
		}
		return result;
	}

	private static bool TryReadDayOfMonth(string text, out int day)
	{
		int result;
		if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out day))
		{
			int num = day;
			result = ((num >= 1 && num <= 28) ? 1 : 0);
		}
		else
		{
			result = 0;
		}
		return (byte)result != 0;
	}

	public bool TryPlan(SaveState state, string npcId, string placeKey, int dayOffset, int time, out MeetupEntry entry, out string reasonCode, out string reason)
	{
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0599: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a7: Unknown result type (might be due to invalid IL or missing references)
		entry = new MeetupEntry();
		reasonCode = string.Empty;
		reason = string.Empty;
		NPC npc = _resolveNpc(npcId);
		NPC val = npc;
		if (((val != null) ? ((Character)val).currentLocation : null) == null)
		{
			return Reject("E_MEETUP_NPC_UNAVAILABLE", "villager '" + npcId + "' is not in the valley", out reasonCode, out reason);
		}
		if (state.Farmhand.Workers.TryGetValue(((Character)npc).Name, out FarmhandWorkerState value) && value.IsHired)
		{
			return Reject("E_MEETUP_NPC_BUSY", ((Character)npc).Name + " works on the farm", out reasonCode, out reason);
		}
		if (!HasHeartsForMeetup(((Character)npc).Name))
		{
			return Reject("E_MEETUP_HEARTS", $"{((Character)npc).Name} is under {2} hearts", out reasonCode, out reason);
		}
		if (dayOffset < 0 || dayOffset > 7)
		{
			return Reject("E_MEETUP_DAY_INVALID", $"meetups can be planned up to {7} days ahead, not {dayOffset}", out reasonCode, out reason);
		}
		if (time < 800 || time > 2200)
		{
			return Reject("E_MEETUP_TIME_INVALID", $"time {time} is outside {800}-{2200}", out reasonCode, out reason);
		}
		if (dayOffset == 0 && time < Utility.ModifyTime(Game1.timeOfDay, 60))
		{
			return Reject("E_MEETUP_TIME_INVALID", $"time {time} is too soon today", out reasonCode, out reason);
		}
		SDate val2 = SDate.Now().AddDays(dayOffset);
		if (Utility.isFestivalDay(val2.Day, val2.Season))
		{
			return Reject("E_MEETUP_FESTIVAL", "the town is busy with a festival that day", out reasonCode, out reason);
		}
		int day = state.Calendar.Day + dayOffset;
		if (Enumerable.Count(state.Meetups.Entries, (MeetupEntry existing) => existing.Status == "scheduled" && existing.Day == day && !string.Equals(existing.NpcName, ((Character)npc).Name, StringComparison.OrdinalIgnoreCase)) >= 3)
		{
			return Reject("E_MEETUP_DAILY_CAP", $"already {3} meetups that day", out reasonCode, out reason);
		}
		if (!TryResolveSpot(placeKey, npc, out string locationName, out Point tile, out string label))
		{
			return Reject("E_MEETUP_PLACE_UNKNOWN", "'" + placeKey + "' is not a place villagers can meet at", out reasonCode, out reason);
		}
		int num = Places.FirstOrDefault((MeetupPlace place) => string.Equals(place.Key, placeKey, StringComparison.OrdinalIgnoreCase))?.OpenTime ?? 0;
		if (time < num)
		{
			return Reject("E_MEETUP_CLOSED", $"{label} opens at {num}", out reasonCode, out reason);
		}
		if (!string.Equals(((Character)npc).currentLocation.Name, locationName, StringComparison.OrdinalIgnoreCase) && _worldTopologyService.FindRoute(_worldTopologyService.BuildGraph(Game1.locations), ((Character)npc).currentLocation.Name, locationName) == null)
		{
			return Reject("E_MEETUP_NO_ROUTE", ((Character)npc).Name + " has no way to reach " + locationName, out reasonCode, out reason);
		}
		tile = PickFreeMeetupTile(state, npc, day, locationName, tile);
		entry = new MeetupEntry
		{
			MeetupId = $"meetup_{day}_{((Character)npc).Name}_{time}_{placeKey.Replace(':', '_')}".ToLowerInvariant(),
			NpcName = ((Character)npc).Name,
			Day = day,
			Time = time,
			PlaceKey = placeKey,
			PlaceLabel = label,
			LocationName = locationName,
			TileX = tile.X,
			TileY = tile.Y,
			CreatedDay = state.Calendar.Day,
			Status = "scheduled"
		};
		return true;
	}

	public bool HasHeartsForMeetup(string npcId)
	{
		NPC val = _resolveNpc(npcId);
		Friendship val2 = default;
		return val != null && ((NetDictionary<string, Friendship, NetRef<Friendship>, SerializableDictionary<string, Friendship>, NetStringDictionary<Friendship, NetRef<Friendship>>>)(object)Game1.player.friendshipData).TryGetValue(((Character)val).Name, ref val2) && val2.Points / 250 >= 2;
	}

	public bool TrySchedule(SaveState state, string npcId, string placeKey, int dayOffset, int time, out MeetupEntry entry, out string reasonCode, out string reason)
	{
		if (!TryPlan(state, npcId, placeKey, dayOffset, time, out entry, out reasonCode, out reason))
		{
			return false;
		}
		MeetupEntry planned = entry;
		MeetupEntry meetupEntry = state.Meetups.Entries.FirstOrDefault((MeetupEntry candidate) => candidate.Status == "scheduled" && string.Equals(candidate.NpcName, planned.NpcName, StringComparison.OrdinalIgnoreCase));
		if (meetupEntry != null && meetupEntry.MeetupId == planned.MeetupId)
		{
			entry = meetupEntry;
			return true;
		}
		if (meetupEntry != null)
		{
			MarkCancelled(state, meetupEntry, "plans changed");
		}
		state.Meetups.Entries.Add(entry);
		state.Facts.Facts["meetup:agreed:" + entry.MeetupId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "meetup"
		};
		UpsertMeetupMemory(state, entry, "active", $"Agreed to meet the player at {entry.PlaceLabel} {DescribeWhen(state, entry)} at {Game1.getTimeOfDayString(time)}.");
		return true;
	}

	public void MarkKept(SaveState state, MeetupEntry entry, LoveLanguageEngineService? loveLanguageEngineService)
	{
		entry.Status = "kept";
		state.Facts.Facts["meetup:kept:" + entry.MeetupId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "meetup"
		};
		UpsertMeetupMemory(state, entry, "kept", "The player kept our plan and met me at " + entry.PlaceLabel + ".");
		string key = entry.NpcName.Trim().ToLowerInvariant();
		state.Social.NpcReputation.TryGetValue(key, out var value);
		state.Social.NpcReputation[key] = Math.Clamp(value + 2, -100, 100);
		loveLanguageEngineService?.CompleteMeetMicroDate(state, entry.NpcName, entry.MeetupId);
	}

	public void MarkBroken(SaveState state, MeetupEntry entry)
	{
		entry.Status = "broken";
		state.Facts.Facts["meetup:broken:" + entry.MeetupId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "meetup"
		};
		UpsertMeetupMemory(state, entry, "broken", "Waited at " + entry.PlaceLabel + " but the player didn't make it. Maybe something came up.");
	}

	public void MarkCancelled(SaveState state, MeetupEntry entry, string reason)
	{
		entry.Status = "cancelled";
		state.Facts.Facts["meetup:cancelled:" + entry.MeetupId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "meetup"
		};
		UpsertMeetupMemory(state, entry, "resolved", $"Our plan to meet at {entry.PlaceLabel} fell through ({reason}); nobody's fault.");
	}

	public bool TryCancelByPlayer(SaveState state, string npcId, out MeetupEntry entry)
	{
		NPC val = _resolveNpc(npcId);
		string npcName = ((val != null) ? ((Character)val).Name : null) ?? npcId;
		entry = state.Meetups.Entries.FirstOrDefault((MeetupEntry candidate) => candidate.Status == "scheduled" && string.Equals(candidate.NpcName, npcName, StringComparison.OrdinalIgnoreCase));
		if (entry == null)
		{
			return false;
		}
		entry.Status = "cancelled";
		state.Facts.Facts["meetup:called_off:" + entry.MeetupId] = new FactValue
		{
			Value = true,
			SetDay = state.Calendar.Day,
			Source = "meetup"
		};
		UpsertMeetupMemory(state, entry, "resolved", "The player let me know ahead of time they couldn't make it to " + entry.PlaceLabel + ". No hard feelings.");
		return true;
	}

	public void ExpirePastMeetups(SaveState state)
	{
		foreach (MeetupEntry item in state.Meetups.Entries.Where((MeetupEntry entry) => entry.Status == "scheduled" && entry.Day < state.Calendar.Day))
		{
			MarkBroken(state, item);
		}
		state.Meetups.Entries.RemoveAll((MeetupEntry entry) => entry.Day < state.Calendar.Day - 7);
	}

	public bool TryResolveSpot(string placeKey, NPC? npc, out string locationName, out Point tile, out string label)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		locationName = string.Empty;
		tile = Point.Zero;
		label = string.Empty;
		GameLocation outdoor;
		Point frontTile;
		if (placeKey.StartsWith("home:", StringComparison.OrdinalIgnoreCase))
		{
			Func<string, NPC?> resolveNpc = _resolveNpc;
			string text = placeKey;
			int length = "home:".Length;
			NPC val = resolveNpc(text.Substring(length, text.Length - length));
			if (val == null || string.IsNullOrWhiteSpace(val.DefaultMap) || !TryFindBuildingFront(val.DefaultMap, null, out outdoor, out frontTile))
			{
				return false;
			}
			label = ((Character)val).displayName + "'s place";
		}
		else
		{
			MeetupPlace meetupPlace = Places.FirstOrDefault((MeetupPlace candidate) => string.Equals(candidate.Key, placeKey, StringComparison.OrdinalIgnoreCase));
			if ((object)meetupPlace == null)
			{
				return false;
			}
			label = meetupPlace.Label;
			if (!string.IsNullOrWhiteSpace(meetupPlace.DoorTarget))
			{
				if (!TryFindBuildingFront(meetupPlace.DoorTarget, meetupPlace.LocationName, out outdoor, out frontTile))
				{
					return false;
				}
			}
			else
			{
				outdoor = Game1.getLocationFromName(meetupPlace.LocationName);
				frontTile = meetupPlace.Tile;
			}
		}
		if (outdoor == null || !_walkabilityService.TryFindNearestWalkableTile(outdoor, frontTile, 4, (Character?)(object)npc, out tile))
		{
			return false;
		}
		locationName = outdoor.NameOrUniqueName ?? outdoor.Name;
		return true;
	}

	private Point PickFreeMeetupTile(SaveState state, NPC npc, int day, string locationName, Point spot)
	{
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		HashSet<Point> hashSet = state.Meetups.Entries.Where((MeetupEntry other) =>
		{
			string status = other.Status;
			bool flag = ((status == "scheduled" || status == "kept") ? true : false);
			return flag && other.Day == day && string.Equals(other.LocationName, locationName, StringComparison.OrdinalIgnoreCase) && !string.Equals(other.NpcName, ((Character)npc).Name, StringComparison.OrdinalIgnoreCase);
		}).Select((Func<MeetupEntry, Point>)((MeetupEntry other) =>
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return new Point(other.TileX, other.TileY);
		})).ToHashSet();
		if (!hashSet.Contains(spot))
		{
			return spot;
		}
		GameLocation locationFromName = Game1.getLocationFromName(locationName);
		for (int num = 1; num <= 4; num++)
		{
			for (int num2 = -num; num2 <= num; num2++)
			{
				for (int num3 = -num; num3 <= num; num3++)
				{
					if (Math.Abs(num3) == num || Math.Abs(num2) == num)
					{
						Point val = new Point(spot.X + num3, spot.Y + num2);
						if (!hashSet.Contains(val) && _walkabilityService.IsTileWalkable(locationFromName, val, (Character?)(object)npc))
						{
							return val;
						}
					}
				}
			}
		}
		return spot;
	}

	private static bool TryFindBuildingFront(string interiorName, string? preferredOutdoorLocation, out GameLocation? outdoor, out Point frontTile)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		outdoor = null;
		frontTile = Point.Zero;
		IEnumerable<GameLocation> enumerable2;
		if (!string.IsNullOrWhiteSpace(preferredOutdoorLocation))
		{
			IEnumerable<GameLocation> enumerable = new GameLocation[1] { Game1.getLocationFromName(preferredOutdoorLocation) };
			enumerable2 = enumerable;
		}
		else
		{
			enumerable2 = Game1.locations.Where((GameLocation location) => location != null && location.IsOutdoors);
		}
		IEnumerable<GameLocation> enumerable3 = enumerable2;
		foreach (GameLocation item in enumerable3)
		{
			if (!(((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)item?.doors)?.Pairs).HasValue)
			{
				continue;
			}
			Enumerator<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>> enumerator2 = ((NetDictionary<Point, string, NetString, SerializableDictionary<Point, string>, NetPointDictionary<string, NetString>>)(object)item.doors).Pairs.GetEnumerator();
			try
			{
				while (enumerator2.MoveNext())
				{
					KeyValuePair<Point, string> current2 = enumerator2.Current;
					if (!string.Equals(current2.Value?.Trim(), interiorName, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					outdoor = item;
					frontTile = new Point(current2.Key.X, current2.Key.Y + 1);
					return true;
				}
			}
			finally
			{
				((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
			}
		}
		return false;
	}

	private void UpsertMeetupMemory(SaveState state, MeetupEntry entry, string status, string summary)
	{
		_npcMemoryService.UpsertImportantMemory(state, entry.NpcName, "meetup:" + entry.MeetupId, "promise", summary, 4, state.Calendar.Day, "npc_only", status, "meetup", entry.MeetupId, string.Empty, entry.PlaceLabel + " " + Game1.getTimeOfDayString(entry.Time), new string[2] { "meetup", entry.PlaceKey });
	}

	private static string DescribeWhen(SaveState state, MeetupEntry entry)
	{
		int num = entry.Day - state.Calendar.Day;
		if (num <= 1)
		{
			return (num == 1) ? "tomorrow" : "today";
		}
		SDate val = SDate.Now().AddDays(num);
		return $"on {val.DayOfWeek}, {Utility.capitalizeFirstLetter(val.SeasonKey)} {val.Day}";
	}

	private static string NormalizeText(string text)
	{
		return text.ToLowerInvariant().Replace('’', '\'');
	}

	private static bool Reject(string code, string message, out string reasonCode, out string reason)
	{
		reasonCode = code;
		reason = message;
		return false;
	}

	static MeetupService()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
	}
}
