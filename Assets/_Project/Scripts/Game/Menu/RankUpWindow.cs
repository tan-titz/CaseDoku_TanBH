using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S23 "Rank up!" after Solved, queued behind the XP table. Param: the new rank's index in XpRules.Ranks.
    // Entrance: the badge slams down like a stamp with a puff of paper and the rank name pops.
    public class RankUpWindow : UIBaseWindow
    {
        [SerializeField] private RectTransform _badge;
        [SerializeField] private TextMeshProUGUI _rank;
        [SerializeField] private TextMeshProUGUI _next;
        [SerializeField] private Button _ok;
        [SerializeField] private BurstView _burst;

        protected override void OnInit() => _ok.OnClicked(OnBack);

        protected override void OnShow(object param)
        {
            XpRules rules = Services.Xp.Rules;
            int index = Mathf.Clamp((int)param, 0, rules.Ranks.Length - 1);
            _rank.text = Strings.Get("rank." + rules.Ranks[index].Key);
            if (index == rules.Ranks.Length - 1) _next.text = Strings.Get("rankup.top");
            else
            {
                (string key, int minXp) = rules.Ranks[index + 1];
                _next.text = Strings.Format("rankup.next", Strings.Get("rank." + key), Strings.Number(minXp));
            }

            UiFx.Stamp(_badge, 0f, 0.2f, () =>
            {
                SoundPlayer.Play(Sfx.Unlock);
                _burst.Play(_badge.position, 14, 280f);
            });
            UiFx.PopIn(_rank.transform, 0.45f, 0.35f, 0.6f);
        }

        public override void OnBack() => UIManager.Instance.Hide(UiName);
    }
}
