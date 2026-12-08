using System;
using CaseDoku.Core;

namespace CaseDoku.Game
{
    // Daily wording shared by the Home card, the Daily tab and the result screen. Day and month names come from
    // the Strings table rather than CultureInfo, so they match the game's language and not the phone's.
    public static class DailyText
    {
        // "Wednesday, Oct 14" / "Thứ Tư, 14/10"
        public static string LongDate(DateTime d) =>
            Strings.Format("daily.date", Strings.Get("weekday." + (int)d.DayOfWeek), Strings.Get("month." + d.Month), d.Day, d.Month);

        // "Oct 14" / "14/10"
        public static string ShortDate(DateTime d) =>
            Strings.Format("daily.short_date", Strings.Get("month." + d.Month), d.Day, d.Month);

        // "Today: Medium · 6×6"
        public static string Today(DailyService daily)
        {
            Difficulty level = daily.TodayLevel;
            int size = daily.TodayCase?.GridSize ?? (level == Difficulty.Easy ? 5 : level == Difficulty.Medium ? 6 : 7);
            return Strings.Format("daily.today", Strings.Level(level), size);
        }
    }
}
