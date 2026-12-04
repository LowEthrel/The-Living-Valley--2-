using System;

namespace StardewLivingRPG.Utils;

public static class CalendarDisplayHelper
{
	private readonly record struct CalendarDisplayParts(string Season, int Year, string Weekday, int DayOfSeason);

	private const int DaysPerSeason = 28;

	private const int DaysPerYear = 112;

	private static readonly string[] SeasonNames = new string[4] { "Spring", "Summer", "Fall", "Winter" };

	private static readonly string[] WeekdayNames = new string[7] { "Mon.", "Tue.", "Wed.", "Thu.", "Fri.", "Sat.", "Sun." };

	public static string FormatSeasonYearWeekdayDay(int absoluteDay)
	{
		CalendarDisplayParts calendarDisplayParts = Resolve(absoluteDay);
		return $"{calendarDisplayParts.Season} Year {calendarDisplayParts.Year} {calendarDisplayParts.Weekday} {calendarDisplayParts.DayOfSeason}";
	}

	public static string FormatWeekdayDay(int absoluteDay)
	{
		CalendarDisplayParts calendarDisplayParts = Resolve(absoluteDay);
		return $"{calendarDisplayParts.Weekday} {calendarDisplayParts.DayOfSeason}";
	}

	public static string FormatWeekdayDayWithSeasonYear(int absoluteDay)
	{
		CalendarDisplayParts calendarDisplayParts = Resolve(absoluteDay);
		return $"{calendarDisplayParts.Weekday} {calendarDisplayParts.DayOfSeason} ({calendarDisplayParts.Season} Year {calendarDisplayParts.Year})";
	}

	public static string FormatSeasonDayYearShort(int absoluteDay)
	{
		CalendarDisplayParts calendarDisplayParts = Resolve(absoluteDay);
		string text = calendarDisplayParts.Season.ToLowerInvariant();
		if (1 == 0)
		{
		}
		string text2 = text switch
		{
			"spring" => I18n.Get("calendar.season.spring", "Spring"), 
			"summer" => I18n.Get("calendar.season.summer", "Summer"), 
			"fall" => I18n.Get("calendar.season.fall", "Fall"), 
			"winter" => I18n.Get("calendar.season.winter", "Winter"), 
			_ => calendarDisplayParts.Season, 
		};
		if (1 == 0)
		{
		}
		string season = text2;
		string year_abbrev = I18n.Get("calendar.abbrev.year", "Yr");
		return I18n.Get("calendar.format.season_day_year_short", "{{season}} {{day}}, {{year_abbrev}} {{year}}", new
		{
			season = season,
			day = calendarDisplayParts.DayOfSeason,
			year_abbrev = year_abbrev,
			year = calendarDisplayParts.Year
		});
	}

	private static CalendarDisplayParts Resolve(int absoluteDay)
	{
		int num = Math.Max(1, absoluteDay);
		int num2 = num - 1;
		int year = num2 / 112 + 1;
		int num3 = num2 % 112;
		int num4 = num3 / 28;
		int num5 = num3 % 28 + 1;
		int num6 = (num5 - 1) % WeekdayNames.Length;
		return new CalendarDisplayParts(SeasonNames[num4], year, WeekdayNames[num6], num5);
	}
}
