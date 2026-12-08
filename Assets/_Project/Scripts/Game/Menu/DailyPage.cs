using System;
using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S13 Daily tab: today's card (date, difficulty, PLAY or "done, next in"), the 7-day streak row with each day's
    // reward, and the leaderboard (Everyone only): LeaderboardView fed by AppServices.Leaderboard, offline until a
    // server adapter registers.
    // Back from a solved Daily it shows the reward landing (step 9b wave 2): the DONE stamp and the day's check slam
    // down, then the day's bulbs fly up to the header's hint pill (and a heart to the heart pill on day 7).
    public class DailyPage : MonoBehaviour
    {
        [SerializeField] private HeaderView _header;
        [SerializeField] private TextMeshProUGUI _date;
        [SerializeField] private TextMeshProUGUI _today;
        [SerializeField] private Button _play;
        [SerializeField] private GameObject _doneRow;
        [SerializeField] private TextMeshProUGUI _nextIn;
        [SerializeField] private RectTransform _doneStamp;
        [SerializeField] private BurstView _burst;
        [SerializeField] private GameObject[] _checks;     // per day of the cycle: finished
        [SerializeField] private Image[] _circles;         // per day: reward circle (ink once finished)
        [SerializeField] private GameObject[] _todayTags;  // per day: TODAY under today's tile
        [SerializeField] private TextMeshProUGUI[] _dayLabels;
        [SerializeField] private TextMeshProUGUI[] _rewards; // "+2" on days 1-6, "1h" on day 7
        [SerializeField] private LeaderboardView _board;

        private const float DoneStampAngle = 6f;

        private AppServices _services;
        private SecondTick _tick;

        public void Init(AppServices services)
        {
            _services = services;
            _header.Bind(services);
            _play.OnClicked(() => GameController.Instance.OpenDaily());
        }

        public void Refresh()
        {
            if (_services == null) return;
            _header.Refresh();
            DailyService daily = _services.Daily;
            bool done = daily.DoneToday;
            _date.text = DailyText.LongDate(daily.Today);
            _today.text = daily.TodayCase != null ? DailyText.Today(daily) : Strings.Get("daily.none");
            _play.gameObject.SetActive(!done);
            _play.interactable = daily.TodayCase != null;
            _doneRow.SetActive(done);
            if (done) ShowNextIn();
            else if (daily.TodayCase != null) UiFx.Breathe(_play.transform, 0.4f);

            Theme theme = Theme.Current;
            int finished = daily.CycleDone;
            int today = daily.TodayCycleDay - 1;
            for (int i = 0; i < _checks.Length; i++)
            {
                _checks[i].SetActive(i < finished);
                _todayTags[i].SetActive(i == today);
                bool last = i == _checks.Length - 1;
                _circles[i].color = last ? theme.colors.accent : i < finished ? theme.colors.ink : theme.colors.paper2;
                _dayLabels[i].text = Strings.Format("daily.day", i + 1);
                _rewards[i].text = last
                    ? Strings.Format("daily.tile_unlimited", (int)daily.Rules.LastDayUnlimited.TotalHours)
                    : "+" + daily.Rules.HintReward;
            }

            var tiles = new List<Transform>();
            foreach (Image circle in _circles) tiles.Add(circle.transform.parent);
            UiFx.Stagger(tiles, 0.1f, 0.04f, 0.28f, 0.6f);
            RefreshBoard();
        }

        // A server may answer later: the page could be gone or showing another day by then.
        private void RefreshBoard()
        {
            string day = LocalDay.Key(_services.Daily.Today);
            _services.Leaderboard.FetchDaily(day, _board.Rows, page =>
            {
                if (this != null && LocalDay.Key(_services.Daily.Today) == day) _board.Show(page);
            });
        }

        // Call after Refresh, with the reward the Daily just paid.
        public void Celebrate(DailyReward reward)
        {
            int day = Mathf.Clamp(reward.Day, 1, _checks.Length) - 1;
            Transform check = _checks[day].transform;
            Transform circle = _circles[day].transform;
            RewardFly.Play(RewardKind.Hint, circle, reward.Hints, 0.85f);
            if (reward.Unlimited > TimeSpan.Zero) RewardFly.Play(RewardKind.Heart, _circles[_circles.Length - 1].transform, 1, 1.1f, hold: false);
            if (_doneRow.activeSelf) UiFx.Stamp(_doneStamp, DoneStampAngle, 0.15f, () => SoundPlayer.Play(Sfx.Streak));
            UiFx.Stamp(check, 0f, 0.45f, () =>
            {
                SoundPlayer.Play(Sfx.Streak);
                _burst.Play(check.position, 10, 160f);
            });
        }

        private void ShowNextIn() => _nextIn.text = Strings.Format("daily.done_next", TimeText.Format(_services.Daily.NextIn));

        private void Update()
        {
            if (_services == null) return;
            if (!_tick.Next()) return;
            if (_doneRow.activeSelf != _services.Daily.DoneToday) Refresh();
            else if (_doneRow.activeSelf) ShowNextIn();
        }
    }
}
