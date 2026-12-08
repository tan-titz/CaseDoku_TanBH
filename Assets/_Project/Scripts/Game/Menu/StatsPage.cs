using System;
using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S12 Stats tab (tab Nội dung N33, Skin A "S12 Stats"): Overview (cases solved, days played, rank, XP), Play streak
    // (current, best, this week Monday to Sunday), Play activity (the last weeks, one column a week), Performance
    // (each story's progress at one difficulty). Weekly progress from N33 is not in the Skin A frame, so not built.
    // Each visit the sections pop in one after another, the numbers count up and the bars fill.
    public class StatsPage : MonoBehaviour
    {
        public const int ActivityWeeks = 21;

        [SerializeField] private HeaderView _header;
        [SerializeField] private RectTransform[] _sections;
        [SerializeField] private TextMeshProUGUI _cases;
        [SerializeField] private TextMeshProUGUI _days;
        [SerializeField] private TextMeshProUGUI _rank;
        [SerializeField] private TextMeshProUGUI _xp;
        [SerializeField] private TextMeshProUGUI _current;
        [SerializeField] private TextMeshProUGUI _best;
        [SerializeField] private Image[] _weekCircles;     // Monday to Sunday
        [SerializeField] private GameObject[] _weekChecks;
        [SerializeField] private TextMeshProUGUI[] _weekLabels;
        [SerializeField] private Image[] _activity;        // week by week, Monday to Sunday in each
        [SerializeField] private Button[] _difficultyButtons;
        [SerializeField] private RectTransform _rowRoot;
        [SerializeField] private StoryProgressRow _rowTemplate;
        [SerializeField] private LayoutElement _performance; // grows with the number of stories
        [SerializeField] private RectTransform _performanceCard;

        private const float RowsTop = 130f, RowHeight = 80f;

        private readonly List<StoryProgressRow> _rows = new List<StoryProgressRow>();
        private AppServices _services;
        private Difficulty _difficulty = Difficulty.Easy;

        public void Init(AppServices services)
        {
            _services = services;
            _header.Bind(services);
            _rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < _difficultyButtons.Length; i++)
            {
                var d = (Difficulty)i;
                _difficultyButtons[i].OnClicked(() =>
                {
                    _difficulty = d;
                    ShowPerformance(true);
                });
            }
        }

        public void Refresh()
        {
            if (_services == null) return;
            _header.Refresh();
            StatsService stats = _services.Stats;
            XpService xp = _services.Xp;
            Theme theme = Theme.Current;

            int cases = _services.TotalSolved;
            UiFx.CountUp(_cases, 0f, cases, 0.5f, v => Strings.Number(Mathf.RoundToInt(v)), 0.15f);
            UiFx.CountUp(_days, 0f, stats.DaysPlayed, 0.5f, v => Strings.Number(Mathf.RoundToInt(v)), 0.15f);
            UiFx.CountUp(_xp, 0f, xp.Total, 0.5f, v => Strings.Number(Mathf.RoundToInt(v)), 0.15f);
            _rank.text = Strings.Get("rank." + xp.Rules.Ranks[xp.RankIndex].Key);

            UiFx.CountUp(_current, 0f, stats.CurrentStreak, 0.4f, v => Mathf.RoundToInt(v).ToString(), 0.3f);
            UiFx.CountUp(_best, 0f, stats.BestStreak, 0.4f, v => Mathf.RoundToInt(v).ToString(), 0.3f);
            for (int i = 0; i < _weekCircles.Length; i++)
            {
                bool played = stats.Played(stats.WeekStart.AddDays(i));
                _weekCircles[i].color = played ? theme.colors.ink : theme.colors.surface;
                _weekChecks[i].SetActive(played);
                _weekLabels[i].text = Strings.Get("stats.day" + i);
            }
            UiFx.Stagger(_weekCircles, 0.35f, 0.05f, 0.25f);

            DateTime first = stats.WeekStart.AddDays(-7 * (ActivityWeeks - 1));
            Color empty = theme.colors.paper2;
            Color future = empty;
            future.a = 0.35f;
            for (int i = 0; i < _activity.Length; i++)
            {
                DateTime day = first.AddDays(i);
                _activity[i].color = day > stats.Today ? future : stats.Played(day) ? theme.colors.ink : empty;
            }

            ShowPerformance(false);
            UiFx.Stagger(_sections, 0.02f, 0.06f, 0.3f, 0.85f);
        }

        // One row per story: cases solved out of the cases at the chosen difficulty.
        private void ShowPerformance(bool fromTab)
        {
            for (int i = 0; i < _difficultyButtons.Length; i++) _difficultyButtons[i].ShowSelected(i == (int)_difficulty);

            CaseLibrary library = _services.Stories.Library;
            var stories = new List<StoryData>(library.Stories);
            while (_rows.Count < stories.Count)
            {
                StoryProgressRow row = Instantiate(_rowTemplate, _rowRoot, false);
                var rect = (RectTransform)row.transform;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -(RowsTop + _rows.Count * RowHeight));
                _rows.Add(row);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                bool on = i < stories.Count;
                _rows[i].gameObject.SetActive(on);
                if (!on) continue;
                string id = stories[i].StoryId;
                int solved = _services.Stories.SolvedCount(id, _difficulty);
                _rows[i].Show(id, stories[i].Name.Get(Locale.Current), solved, library.Cases(id, _difficulty).Count,
                    fromTab ? 0f : 0.3f + i * 0.08f);
            }

            float cardHeight = RowsTop + stories.Count * RowHeight + 20f;
            _performanceCard.sizeDelta = new Vector2(_performanceCard.sizeDelta.x, cardHeight);
            _performance.preferredHeight = _performanceCard.anchoredPosition.y * -1f + cardHeight + 40f;
        }
    }
}
