using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace CaseDoku.Game
{
    // S10 XP table (tab Gameplay G30): difficulty, time and case-solved rows, the total, and the rank bar.
    // Entrance (step 10a): the rows pop in one by one while their numbers count up, the total counts up, then the bar
    // runs from the old total to the new one; crossing a rank empties it and carries on under the new rank's name.
    public class XpPanelView : MonoBehaviour
    {
        [SerializeField] private RectTransform[] _rows;      // difficulty, time, case solved
        [SerializeField] private TextMeshProUGUI[] _labels;
        [SerializeField] private TextMeshProUGUI[] _values;
        [SerializeField] private TextMeshProUGUI _total;
        [SerializeField] private RectTransform _barFill;     // anchorMax.x is the share of the current rank
        [SerializeField] private TextMeshProUGUI _barLabel;

        private XpRules _rules;
        private Tween _bar;

        // Fills the table and plays its entrance after `delay`; returns when the bar has finished.
        public float Play(XpAward award, XpRules rules, float delay)
        {
            _rules = rules;
            string level = Strings.Level(award.Level);
            _labels[0].text = Strings.Format("result.xp_level", level);
            _labels[1].text = Strings.Format("result.xp_time", TimeText.Elapsed(Mathf.FloorToInt(award.Seconds)));
            _labels[2].text = Strings.Get(award.First ? "result.xp_solved" : "result.xp_replay");
            int[] parts = { award.LevelXp, award.TimeXp, award.SolvedXp };

            const float step = 0.08f, count = 0.35f;
            for (int i = 0; i < _rows.Length; i++)
            {
                float at = delay + i * step;
                UiFx.PopIn(_rows[i], at, 0.25f, 0.85f);
                UiFx.CountUp(_values[i], 0f, parts[i], count, Xp, at);
            }
            float totalAt = delay + 0.3f;
            UiFx.CountUp(_total, 0f, award.Total, 0.5f, Xp, totalAt);

            ShowRank(award.Before);
            _bar?.Kill();
            float barAt = totalAt + 0.3f, barTime = award.After > award.Before ? 0.8f : 0f;
            if (barTime > 0f)
                _bar = DOVirtual.Float(award.Before, award.After, barTime, v => ShowRank(Mathf.RoundToInt(v)))
                    .SetEase(Ease.OutCubic).SetDelay(barAt).SetUpdate(true).SetLink(gameObject);
            return barAt + barTime;
        }

        // Jumps every number and the bar to where they end.
        public void Finish()
        {
            foreach (RectTransform row in _rows) row.DOComplete();
            foreach (TextMeshProUGUI value in _values) value.DOComplete();
            _total.DOComplete();
            _bar?.Complete();
        }

        private static string Xp(float v) => Strings.Format("result.xp_value", Strings.Number(Mathf.RoundToInt(v)));

        private void ShowRank(int xp)
        {
            int index = _rules.RankIndex(xp);
            string name = Strings.Get("rank." + _rules.Ranks[index].Key);
            bool top = index == _rules.Ranks.Length - 1;
            float share = 1f;
            if (top) _barLabel.text = Strings.Format("result.rank_bar_max", name, Strings.Number(xp));
            else
            {
                int from = _rules.Ranks[index].MinXp, to = _rules.Ranks[index + 1].MinXp;
                share = (xp - from) / (float)(to - from);
                _barLabel.text = Strings.Format("result.rank_bar", name, Strings.Number(xp), Strings.Number(to));
            }
            _barFill.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
        }
    }
}
