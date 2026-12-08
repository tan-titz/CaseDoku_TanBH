using System;

namespace CaseDoku.Core
{
    // Heart numbers from the sheet tab "Tham số" (Tim group).
    public sealed class HeartRules
    {
        public int Max = 10;                                   // T02
        public TimeSpan RegenTime = TimeSpan.FromMinutes(15);  // T03
        public int WrongSubmitCost = 1;                        // T04
        public int LeaveCost = 1;                              // T06: leaving a case once someone is on the board
    }

    // Hearts (stamina). Nothing ticks: the save keeps the moment the current heart started refilling (T30),
    // and every read works out how many hearts the time since then has given, even across app restarts.
    // Unlimited hearts (T12): until a moment in the save, nothing costs a heart; the day 7 Daily reward gives them now,
    // the Shop passes later. Server time (T31) comes with the online step.
    public sealed class HeartService
    {
        private readonly ProgressStore _store;
        private readonly IClock _clock;

        public HeartRules Rules { get; }

        public event Action Changed;

        public HeartService(ProgressStore store, IClock clock, HeartRules rules = null)
        {
            _store = store;
            _clock = clock;
            Rules = rules ?? new HeartRules();
        }

        private PlayerProgress Data => _store.Data;

        public int Max => Rules.Max;

        public int Current
        {
            get
            {
                Refill();
                return Data.Hearts;
            }
        }

        public bool CanPlay => IsUnlimited || Current > 0;

        public bool IsUnlimited => _clock.UtcNow.Ticks < Data.UnlimitedHeartsUntil;

        public TimeSpan UnlimitedLeft => IsUnlimited ? TimeSpan.FromTicks(Data.UnlimitedHeartsUntil - _clock.UtcNow.Ticks) : TimeSpan.Zero;

        // Adds to any time still left.
        public void AddUnlimited(TimeSpan time)
        {
            if (time <= TimeSpan.Zero) return;
            long from = Math.Max(_clock.UtcNow.Ticks, Data.UnlimitedHeartsUntil);
            Data.UnlimitedHeartsUntil = from + time.Ticks;
            Commit();
        }
        public bool IsFull => Current >= Max;

        // Time until the next heart; null when full (or over the max, which never refills, T08).
        public TimeSpan? NextHeartIn
        {
            get
            {
                if (IsFull) return null;
                TimeSpan left = new DateTime(Data.HeartRegenFrom, DateTimeKind.Utc) + Rules.RegenTime - _clock.UtcNow;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        public TimeSpan? FullIn
        {
            get
            {
                TimeSpan? next = NextHeartIn;
                if (next == null) return null;
                return next.Value + TimeSpan.FromTicks(Rules.RegenTime.Ticks * (Max - Data.Hearts - 1));
            }
        }

        // T04: a wrong Submit costs a heart at once.
        public void LoseForWrongSubmit() => Lose(Rules.WrongSubmitCost);

        // T06: leaving a case costs a heart once at least one person is on the board (the caller checks that).
        public void LoseForLeaving() => Lose(Rules.LeaveCost);

        // Losing the first heart from full starts the refill clock.
        private void Lose(int amount)
        {
            if (IsUnlimited) return;
            Refill();
            if (Data.Hearts <= 0 || amount <= 0) return;
            if (Data.Hearts == Max) Data.HeartRegenFrom = _clock.UtcNow.Ticks;
            Data.Hearts = Math.Max(0, Data.Hearts - amount);
            Commit();
        }

        // Hearts from ads or purchases may go over the max (T08).
        public void Add(int amount)
        {
            Refill();
            Data.Hearts += amount;
            if (Data.Hearts >= Max) Data.HeartRegenFrom = 0;
            Commit();
        }

        private void Refill()
        {
            if (Data.Hearts >= Max)
            {
                if (Data.HeartRegenFrom != 0) { Data.HeartRegenFrom = 0; _store.Save(); }
                return;
            }

            long now = _clock.UtcNow.Ticks;
            if (Data.HeartRegenFrom == 0)
            {
                Data.HeartRegenFrom = now;
                _store.Save();
                return;
            }

            // A clock set back gives nothing until it passes the saved moment again (T31).
            long elapsed = now - Data.HeartRegenFrom;
            if (elapsed < Rules.RegenTime.Ticks) return;

            int gained = (int)Math.Min(elapsed / Rules.RegenTime.Ticks, Max - Data.Hearts);
            Data.Hearts += gained;
            Data.HeartRegenFrom = Data.Hearts >= Max ? 0 : Data.HeartRegenFrom + gained * Rules.RegenTime.Ticks;
            Commit();
        }

        private void Commit()
        {
            _store.Save();
            Changed?.Invoke();
        }
    }
}
