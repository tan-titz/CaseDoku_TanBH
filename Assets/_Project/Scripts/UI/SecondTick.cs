using System;

namespace CaseDoku.UI
{
    // For text that changes at most once a second (countdowns, an ad that may finish loading): Next() is true on the
    // first call in each new second of the clock, so an Update can skip the frames in between.
    public struct SecondTick
    {
        private long _second;

        public bool Next()
        {
            long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;
            if (now == _second) return false;
            _second = now;
            return true;
        }
    }
}
