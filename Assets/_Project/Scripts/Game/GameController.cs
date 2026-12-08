using CaseDoku.Core;
using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.Game
{
    // Screen flow between the menu shell and a case. AppRoot starts it.
    //   Home / case select --OpenCase--> game --Leave--> Home
    //   game --Solved, Continue--> case select of that story and difficulty (the Daily tab for a Daily case)
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        private AppServices _services;

        private void Awake() => Instance = this;

        public void Begin(AppServices services)
        {
            _services = services;
            UIManager.Instance.Show(UiName.Main, new MainParam { Tab = MainTab.Home });
#if UNITY_EDITOR
            // CaseDoku > Play > Play case... and the Level Editor's Play in Unity (Editor/PlayCase.cs): that case at once.
            string play = UnityEditor.SessionState.GetString("CaseDoku.PlayCase.Json", "");
            if (play != "")
            {
                UnityEditor.SessionState.EraseString("CaseDoku.PlayCase.Json");
                services.Resume.Clear();
                UIManager.Instance.Hide(UiName.Main);
                UIManager.Instance.Show(UiName.GameScreen, new GameScreenParam { Case = CaseJson.Parse(play) });
                return;
            }
#endif
            // F01: until the guided first case is solved, every start opens it from the beginning (a board the phone
            // closed mid-guide is not reopened as it was).
            if (!services.GuideDone) PlayGuidedCase();
            else ResumeCase();
        }

        // A case the phone closed mid-play opens again as it was left. Its Daily is gone after midnight, and with no
        // hearts the hearts popup comes first (T10); closing it drops the board, as leaving would.
        private void ResumeCase()
        {
            CaseData c = _services.Resume.Case;
            if (c == null)
            {
                _services.Resume.Clear();
                return;
            }
            UIManager ui = UIManager.Instance;
            if (!_services.Hearts.CanPlay)
            {
                ui.Show(UiName.Hearts, new HeartsParam { OnGotHeart = ResumeCase, OnClosed = _services.Resume.Clear });
                return;
            }
            ui.Hide(UiName.Main);
            ui.Show(UiName.GameScreen, new GameScreenParam { Case = c, Saved = _services.Resume.Board });
        }

        private bool _guidedCase; // the guided case goes back Home when solved, and the S15 pages follow (F01)

        // F01 (teacher's request 2026-11-16): the first case is played with a pointing hand and has to be finished
        // before anything else; GameScreenWindow blocks every other tap while it runs.
        private void PlayGuidedCase()
        {
            _services.Resume.Clear();
            CaseData c = _services.Stories.Library.Find(Guide.FirstCaseId);
            if (c == null)
            {
                // No first case in this build: nothing to guide, so never ask again.
                Debug.LogError($"[CaseDoku] Guided case {Guide.FirstCaseId} is missing");
                _services.MarkGuideDone();
                return;
            }
            _guidedCase = true;
            OpenCase(c, Guide.For(c));
        }

        public void OpenCase(CaseData c) => OpenCase(c, null);

        // PLAY on the Home Daily card and the Daily tab: today's Daily, unless the pool has none or it is done.
        public void OpenDaily()
        {
            CaseData today = _services.Daily.TodayCase;
            if (today != null && !_services.Daily.DoneToday) OpenCase(today);
        }

        private void OpenCase(CaseData c, Guide guide)
        {
            UIManager ui = UIManager.Instance;
            // T10: no case with zero hearts. Getting a heart in the popup opens the case straight away.
            if (!_services.Hearts.CanPlay)
            {
                ui.Show(UiName.Hearts, new HeartsParam { OnGotHeart = () => OpenCase(c, guide) });
                return;
            }
            SoundPlayer.Play(Sfx.CaseOpen);
            ui.Hide(UiName.Main);
            ui.Show(UiName.GameScreen, new GameScreenParam { Case = c, Guide = guide });
        }

        // Leaving loses the board (G29).
        public void LeaveCase()
        {
            _guidedCase = false;
            _services.Resume.Clear();
            ReturnToMenu(new MainParam { Tab = MainTab.Home });
        }

        public void AfterSolved(CaseData c, DailyReward reward = null)
        {
            bool guided = _guidedCase;
            _guidedCase = false;
            ReturnToMenu(guided ? new MainParam { Tab = MainTab.Home }
                : DailyPool.IsDaily(c) ? new MainParam { Tab = MainTab.Daily, DailyReward = reward }
                : new MainParam { Tab = MainTab.Story, StoryId = c.StoryId, Difficulty = c.Level });
            // F01: after the guided case, the S15 pages go over Home (after any popup still queued); X leaves them.
            if (guided) UIManager.Instance.Enqueue(UiName.Tutorial);
        }

        // S20 PLAY NOW: that story's case select, Easy.
        public void OpenStory(string storyId) =>
            ReturnToMenu(new MainParam { Tab = MainTab.Story, StoryId = storyId, Difficulty = Difficulty.Easy });

        private static void ReturnToMenu(MainParam param)
        {
            UIManager ui = UIManager.Instance;
            ui.Hide(UiName.Solved);
            ui.Hide(UiName.Failed);
            ui.Hide(UiName.GameScreen);
            ui.Show(UiName.Main, param);
        }
    }
}
