using System;
using CaseDoku.Core;

namespace CaseDoku.Tests
{
    // A clock the test moves by hand (hearts refill, Daily streaks, stats by day, ad cooldowns).
    internal sealed class FakeClock : IClock
    {
        public FakeClock() { }

        public FakeClock(DateTime utc) => UtcNow = utc;

        public DateTime UtcNow { get; set; }

        public static FakeClock LocalNoon(int y, int m, int d)
        {
            var clock = new FakeClock();
            clock.SetLocal(y, m, d);
            return clock;
        }

        // Noon local time, so the local date is that day in any time zone.
        public void SetLocal(int y, int m, int d) => UtcNow = new DateTime(y, m, d, 12, 0, 0, DateTimeKind.Local).ToUniversalTime();

        public void Pass(double minutes) => UtcNow = UtcNow.AddMinutes(minutes);

        public void Days(int n) => UtcNow = UtcNow.AddDays(n);
    }
}
