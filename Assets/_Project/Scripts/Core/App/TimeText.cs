using System;
using System.Globalization;

namespace CaseDoku.Core
{
    public static class TimeText
    {
        // Countdowns (heart refill): 12:30 under an hour, 2:12:30 above. Rounds up, so 0:00 only shows at the end.
        public static string Format(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            int total = (int)Math.Ceiling(t.TotalSeconds);
            int h = total / 3600, m = total / 60 % 60, s = total % 60;
            return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m}:{s:00}";
        }

        // The case timer: whole seconds played as minutes:seconds (75:05 after 75 minutes, no hours).
        public static string Elapsed(int seconds)
        {
            if (seconds < 0) seconds = 0;
            return $"{seconds / 60}:{seconds % 60:00}";
        }
    }

    // The player's local calendar days, as the save writes them: yyyy-MM-dd in the Gregorian calendar whatever the
    // phone's culture (a Thai phone would otherwise write 2569). Daily streak, days played and the daily ad counts.
    public static class LocalDay
    {
        public static DateTime Today(IClock clock) => clock.UtcNow.ToLocalTime().Date;

        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static bool TryParse(string key, out DateTime date) =>
            DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
