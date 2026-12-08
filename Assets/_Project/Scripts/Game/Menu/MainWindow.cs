using CaseDoku.Core;
using CaseDoku.UI;
using UnityEngine;

namespace CaseDoku.Game
{
    public enum MainTab { Stats = 0, Story = 1, Home = 2, Daily = 3, Shop = 4 }

    public class MainParam
    {
        public MainTab Tab = MainTab.Home;
        public string StoryId;           // with Tab = Story: open that story's case select
        public Difficulty Difficulty;
        public DailyReward DailyReward;  // with Tab = Daily: a Daily was just solved, show its reward landing
    }

    // The menu shell: five pages behind the bottom bar.
    // Pages read the services; the window only routes tabs, Back and language changes.
    public class MainWindow : UIBaseWindow
    {
        [SerializeField] private NavBar _nav;
        [SerializeField] private HomePage _home;
        [SerializeField] private StoryPage _story;
        [SerializeField] private DailyPage _daily;
        [SerializeField] private StatsPage _stats;
        [SerializeField] private ShopPage _shop;

        protected override void OnInit()
        {
            _home.Init(Services);
            _story.Init(Services);
            _daily.Init(Services);
            _stats.Init(Services);
            _shop.Init(Services);
            _nav.Init();
            _nav.Changed += tab =>
            {
                if (tab == (int)MainTab.Shop) GameEvents.ShopOpened();
                Refresh();
            };
            _nav.Reselected += OnReselected;
            Locale.Changed += Refresh;
        }

        private void OnDestroy() => Locale.Changed -= Refresh;

        protected override void OnShow(object param)
        {
            var p = param as MainParam;
            if (p == null)
            {
                if (_nav.Current < 0) _nav.Open((int)MainTab.Home);
                Refresh();
                return;
            }
            if (p.Tab == MainTab.Story)
            {
                if (p.StoryId != null) _story.ShowCases(p.StoryId, p.Difficulty);
                else _story.ShowList();
            }
            _nav.Open((int)p.Tab); // fires Changed, which refreshes the page
            if (p.Tab == MainTab.Daily && p.DailyReward != null) _daily.Celebrate(p.DailyReward);
        }

        // Back: case select returns to the story list, any other tab returns to Home; Home stays.
        public override void OnBack()
        {
            if (_nav.Current == (int)MainTab.Story && _story.InCaseSelect) _story.ShowList();
            else if (_nav.Current != (int)MainTab.Home) _nav.Select((int)MainTab.Home);
        }

        // Tapping Story again inside a story's case select goes back to the story list.
        private void OnReselected(int tab)
        {
            if (tab == (int)MainTab.Story && _story.InCaseSelect) _story.ShowList();
        }

        private void Refresh()
        {
            if (_nav.Current == (int)MainTab.Home) _home.Refresh();
            else if (_nav.Current == (int)MainTab.Story) _story.Refresh();
            else if (_nav.Current == (int)MainTab.Daily) _daily.Refresh();
            else if (_nav.Current == (int)MainTab.Stats) _stats.Refresh();
            else if (_nav.Current == (int)MainTab.Shop) _shop.Refresh();
        }
    }
}
