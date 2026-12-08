using System.Collections.Generic;
using System.Text;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class CaseResultParam
    {
        public PuzzleState State;
        public SubmitResult Submit;     // broken rules (Failed); Solved: XP, Daily reward, new suspect, what it opened
    }

    // S09 Failed and S10 Solved share this script; the scene builder makes one prefab of each.
    // Failed lists the broken rules only, never the wrong cells (L18); Try Again returns to the same board (L17).
    // Solved shows the answer board with the murderer tagged (L12) and the XP table (G30). Once the table has played,
    // the popups that follow a solve open one at a time (S10): new suspect (S22), rank up (S23), Daily reward (S21),
    // plot chapter (S19), new story (S20).
    // Entrance (step 9b): Solved pops its title, lands the murderer, slams the CASE CLOSED stamp with a puff of paper;
    // Failed shakes its title, pops the heart card and lists the broken rules one by one.
    // Continue during Solved's entrance skips to its end and opens the popups; the next tap leaves.
    public class CaseResultWindow : UIBaseWindow
    {
        [SerializeField] private bool _solved;
        [SerializeField] private TextMeshProUGUI _caseName;
        [SerializeField] private TextMeshProUGUI _caseInfo;
        [SerializeField] private BoardView _board;
        [SerializeField] private TextMeshProUGUI _body;         // Failed only: the broken rules
        [SerializeField] private ScrollRect _bodyScroll;        // Failed only
        [SerializeField] private XpPanelView _xp;               // Solved only
        [SerializeField] private Button _action;
        [SerializeField] private TextMeshProUGUI _heartsLeft;   // Failed only: "8 hearts left"
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _heartCard;     // Failed only
        [SerializeField] private RectTransform _stamp;         // Solved only: CASE CLOSED
        [SerializeField] private CanvasGroup _stampGroup;
        [SerializeField] private BurstView _burst;

        private const float StampAngle = 8f;

        private CaseData _case;
        private SubmitResult _submit;
        private Tween _popupsDelay;
        private bool _popupsOpened;

        protected override void OnInit()
        {
            _action.OnClicked(OnBack);
        }

        protected override void OnShow(object param)
        {
            var p = (CaseResultParam)param;
            PuzzleState state = p.State;
            CaseData c = state.Case;
            _case = c;
            _submit = p.Submit;
            string level = Strings.Level(c.Level).ToUpperInvariant();
            if (DailyPool.IsDaily(c))
            {
                _caseName.text = Strings.Get("daily.title");
                _caseInfo.text = Strings.Format("result.daily_info", DailyText.ShortDate(Services.Daily.Today), level);
            }
            else
            {
                StoryData story = Services.Stories.Library.Story(c.StoryId);
                _caseName.text = (story != null ? story.Name.Get(Locale.Current) : c.StoryId).ToUpperInvariant();
                _caseInfo.text = Strings.Format("result.case_info", c.CaseNumber, level);
            }

            string murderer = _solved ? SubmitChecker.FindMurderer(state.Board, state.Placement, c.VictimId) : null;
            _board.Build(state.Board, 900f);
            _board.Render(pos =>
            {
                string who = state.PersonAt(pos);
                return new CellLook { Person = who, Murderer = who != null && who == murderer };
            });

            if (_solved) PlaySolved();
            else
            {
                PlayFailed(p.Submit.Violations, state.Board);
                _bodyScroll.verticalNormalizedPosition = 1f;
                _heartsLeft.text = Strings.Format("result.hearts_left", Services.Hearts.Current);
            }
        }

        public override void OnBack()
        {
            if (_solved && !_popupsOpened) FinishSolved();
            // A04: Continue and Try Again may show an interstitial first (AdsService decides), never before the
            // out-of-hearts popup.
            else if (_solved) Services.Ads.ShowInterstitial(AdPlacement.AfterSubmit, () => GameController.Instance.AfterSolved(_case, _submit.DailyReward));
            else if (Services.Hearts.CanPlay)
                Services.Ads.ShowInterstitial(AdPlacement.AfterSubmit, () => UIManager.Instance.Hide(UiName)); // Try Again: same board (L17)
            else
            {
                // T10: out of hearts. A heart from the popup returns to the same board; closing it goes Home.
                UIManager.Instance.Show(UiName.Hearts, new HeartsParam
                {
                    OnGotHeart = () => UIManager.Instance.Hide(UiName),
                    OnClosed = GameController.Instance.LeaveCase
                });
            }
        }

        private void PlaySolved()
        {
            UiFx.PopIn(_title.transform, 0.05f, 0.35f, 0.6f);
            _board.CelebrateMurderer(0.25f);
            // No sound of its own: the Win jingle from Submit is still playing when the stamp lands.
            UiFx.Stamp(_stamp, StampAngle, 0.55f, () => _burst.Play(_stamp.position, 14, 260f), _stampGroup);
            _popupsOpened = false;
            float end = _submit.Xp != null ? _xp.Play(_submit.Xp, Services.Xp.Rules, 0.8f) : 0.8f;
            _popupsDelay?.Kill();
            _popupsDelay = DOVirtual.DelayedCall(end + 0.25f, OpenPopups, true).SetLink(gameObject);
        }

        private void FinishSolved()
        {
            _title.transform.DOComplete();
            _stamp.DOComplete();
            _xp.Finish();
            _popupsDelay?.Kill();
            OpenPopups();
        }

        // The popups that follow a solve, in the order of tab Màn hình S10: new suspect card (S22), rank up (S23),
        // Daily reward (S21), plot chapter (S19), new story (S20).
        private void OpenPopups()
        {
            if (_popupsOpened) return;
            _popupsOpened = true;
            XpRules rules = Services.Xp.Rules;
            UIManager ui = UIManager.Instance;
            XpAward xp = _submit.Xp;
            StoryUnlocks unlocks = _submit.Unlocks;
            if (_submit.NewSuspect != null) ui.Enqueue(UiName.NewSuspect, _submit.NewSuspect);
            if (xp != null && rules.RankIndex(xp.After) > rules.RankIndex(xp.Before)) ui.Enqueue(UiName.RankUp, rules.RankIndex(xp.After));
            if (_submit.DailyReward != null) ui.Enqueue(UiName.DailyReward, _submit.DailyReward);
            if (unlocks != null && unlocks.Chapter >= 0)
                ui.Enqueue(UiName.Plot, new PlotParam { StoryId = unlocks.StoryId, NewChapter = unlocks.Chapter });
            if (unlocks?.NewStory != null) ui.Enqueue(UiName.NewStory, unlocks.NewStory);
        }

        private void PlayFailed(List<Violation> violations, Board board)
        {
            _title.transform.DOComplete();
            _title.transform.DOPunchRotation(new Vector3(0f, 0f, 6f), 0.5f, 8, 0.6f).LinkTo(_title);
            if (_heartCard != null) UiFx.PopIn(_heartCard, 0.1f, 0.35f, 0.6f);
            // The broken rules appear one line at a time.
            _body.DOKill();
            _body.text = FailedText(violations, board, 0);
            DOVirtual.Int(0, violations.Count, 0.15f * violations.Count, k => _body.text = FailedText(violations, board, k))
                .SetDelay(0.25f).SetEase(Ease.Linear).SetUpdate(true).SetLink(_body.gameObject).SetTarget(_body);
        }

        private static string FailedText(List<Violation> violations, Board board, int shown)
        {
            var sb = new StringBuilder("<b>" + Strings.Get("result.rules_broken") + "</b>\n");
            for (int i = 0; i < shown && i < violations.Count; i++)
                sb.Append("\n•  ").Append(RuleText(violations[i], board)).Append('\n');
            return sb.ToString();
        }

        private static string RuleText(Violation v, Board board)
        {
            switch (v.Kind)
            {
                case RuleKind.OneInEachRow: return Strings.Get("rule.row");
                case RuleKind.OneInEachColumn: return Strings.Get("rule.column");
                case RuleKind.NotOnBlockedCell: return Strings.Get("rule.blocked");
                case RuleKind.VictimWithOne: return Strings.Get("rule.victim");
                default: return ClueText.Build(v.Clue, board, Locale.Current);
            }
        }
    }
}
