using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // The Daily card on Home (S01). Not played yet: today's difficulty, the 7-day streak dots and PLAY.
    // Played: the time until the next Daily, the streak and a DONE stamp (frame "S01 Thẻ Daily khi đã xong").
    public class DailyCardView : MonoBehaviour
    {
        [SerializeField] private GameObject _todo;
        [SerializeField] private TextMeshProUGUI _today;
        [SerializeField] private GameObject[] _ticks;      // one check per finished day of the cycle
        [SerializeField] private TextMeshProUGUI _streakLine;
        [SerializeField] private Button _play;
        [SerializeField] private GameObject _done;
        [SerializeField] private TextMeshProUGUI _nextIn;
        [SerializeField] private TextMeshProUGUI _streak;

        private AppServices _services;
        private SecondTick _tick;

        public void Init(AppServices services)
        {
            _services = services;
            _play.OnClicked(() => GameController.Instance.OpenDaily());
        }

        public void Refresh()
        {
            if (_services == null) return;
            DailyService daily = _services.Daily;
            bool done = daily.DoneToday;
            _todo.SetActive(!done);
            _done.SetActive(done);
            if (done)
            {
                _streak.text = daily.Streak.ToString();
                ShowNextIn();
                return;
            }
            _today.text = daily.TodayCase != null ? DailyText.Today(daily) : Strings.Get("daily.none");
            _play.interactable = daily.TodayCase != null;
            int ticks = daily.CycleDone;
            for (int i = 0; i < _ticks.Length; i++) _ticks[i].SetActive(i < ticks);
            _streakLine.text = Strings.Format("daily.streak_line", ticks, daily.Rules.StreakLength, daily.Rules.HintReward);
        }

        private void ShowNextIn() => _nextIn.text = Strings.Format("daily.done_next", TimeText.Format(_services.Daily.NextIn));

        // Counts down once played; a new day turns the card back to PLAY.
        private void Update()
        {
            if (_services == null) return;
            if (!_tick.Next()) return;
            if (_done.activeSelf != _services.Daily.DoneToday) Refresh();
            else if (_done.activeSelf) ShowNextIn();
        }
    }
}
