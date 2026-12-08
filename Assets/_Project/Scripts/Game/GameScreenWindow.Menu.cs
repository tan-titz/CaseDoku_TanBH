using CaseDoku.Core;
using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.Game
{
    // S04, the gear menu and leaving: Replay and Home (both cost a heart once someone is on the board, T06, G34).
    public partial class GameScreenWindow
    {
        // Android back opens the gear menu, as the gear does; leaving is its Home button.
        public override void OnBack()
        {
            if (!Guided) OpenMenu();
        }

        // Once someone is on the board, leaving or replaying costs a heart (T06), and the menu and dialog say so.
        private bool CostsHeart => _state != null && _state.PlayerPlaced > 0 && !Services.Hearts.IsUnlimited &&
                                   Services.Hearts.Current > 0;

        private void OpenMenu()
        {
            if (_finishing || _state == null || Guided || UIManager.Instance.IsShowing(UiName.GameMenu)) return;
            SkipIntro();
            CancelDrag();
            CaseData c = _state.Case;
            string level = Strings.Level(c.Level);
            string clock = TimeText.Elapsed(Mathf.FloorToInt(_seconds));
            UIManager.Instance.Show(UiName.GameMenu, new GameMenuParam
            {
                CaseLine = DailyPool.IsDaily(c)
                    ? Strings.Format("game.menu.daily_line", level, clock)
                    : Strings.Format("game.menu.case_line", c.CaseNumber.ToString("00"), level, clock),
                CostsHeart = CostsHeart,
                OnReplay = AskReplay,
                OnHome = AskLeave
            });
        }

        // S17: leaving loses the board (G29) and goes back to Home, and costs a heart once someone is on it (T06).
        private void AskLeave()
        {
            if (_finishing) return;
            bool costsHeart = CostsHeart;
            UIManager.Instance.Show(UiName.Confirm, new ConfirmParam
            {
                Title = Strings.Get("game.leave.title"),
                Body = Strings.Get(costsHeart ? "game.leave.body_heart" : "game.leave.body"),
                Ok = Strings.Get(costsHeart ? "game.leave.ok_heart" : "game.leave.ok"),
                Cancel = Strings.Get("game.leave.cancel"),
                OnOk = () =>
                {
                    if (costsHeart) Services.Hearts.LoseForLeaving();
                    GameEvents.CaseLeft(_state, Services.Cases.Tries(_state.Case.CaseId), _seconds);
                    GameController.Instance.LeaveCase();
                }
            });
        }

        // Replay starts the case over: empty board, clock at 0. With someone on the board it costs a heart like leaving
        // (G34), so it asks first; an empty board starts over at once. Hints already bought stay shown.
        private void AskReplay()
        {
            if (_finishing || _state == null) return;
            if (!CostsHeart)
            {
                Replay();
                return;
            }
            UIManager.Instance.Show(UiName.Confirm, new ConfirmParam
            {
                Title = Strings.Get("game.replay.title"),
                Body = Strings.Get("game.replay.body_heart"),
                Ok = Strings.Get("game.replay.ok_heart"),
                Cancel = Strings.Get("game.leave.cancel"),
                OnOk = () =>
                {
                    Services.Hearts.LoseForLeaving();
                    // That was the last heart: no case without one (T10). A heart from the popup starts the replay;
                    // closing it leaves the case.
                    if (!Services.Hearts.CanPlay)
                    {
                        UIManager.Instance.Show(UiName.Hearts, new HeartsParam
                        {
                            OnGotHeart = Replay,
                            OnClosed = () => GameController.Instance.LeaveCase()
                        });
                        return;
                    }
                    Replay();
                }
            });
        }

        private void Replay()
        {
            if (_state == null) return;
            // Analytics: the old attempt was given up, a new one starts.
            CaseData c = _state.Case;
            GameEvents.CaseLeft(_state, Services.Cases.Tries(c.CaseId), _seconds);
            // Only the hints carry over: they were paid for, and they are facts about this case.
            var keep = new SavedBoard { CaseId = c.CaseId, HintsShown = _state.HintsShown };
            Services.Resume.Clear(); // the old board is gone; the new one is kept on the next pause as usual
            StartCase(c, _state.HintsShown > 0 ? keep : null);
            GameEvents.CaseStarted(c, Services.Cases.StartTry(c.CaseId), resumed: false, guided: false);
        }
    }
}
