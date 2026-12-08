using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S13 leaderboard card (tab Everyone): a fixed number of rows built by the builder (rank, name, time), the player's
    // own row on yellow, and a status line. Online it lists the best times and puts the player in the last row when
    // they are not in the top; offline (no server yet) it shows only the player's time and says the board is coming.
    public class LeaderboardView : MonoBehaviour
    {
        [SerializeField] private GameObject[] _rows;
        [SerializeField] private Image[] _rowBacks;
        [SerializeField] private TextMeshProUGUI[] _ranks;
        [SerializeField] private TextMeshProUGUI[] _names;
        [SerializeField] private TextMeshProUGUI[] _times;
        [SerializeField] private TextMeshProUGUI _status;

        public int Rows => _rows.Length;

        public void Show(LeaderboardPage page)
        {
            int shown = 0;
            bool meShown = false;
            if (page != null && page.State == LeaderboardState.Online)
            {
                foreach (LeaderboardEntry e in page.Top)
                {
                    if (shown == _rows.Length) break;
                    // keep the last row for the player when they are not in the top
                    if (shown == _rows.Length - 1 && page.Me != null && !meShown && !e.IsMe) break;
                    SetRow(shown++, e);
                    meShown |= e.IsMe;
                }
            }
            if (page?.Me != null && !meShown && shown < _rows.Length) SetRow(shown++, page.Me);
            for (int i = shown; i < _rows.Length; i++) _rows[i].SetActive(false);

            _status.text = Strings.Get(page == null || page.State == LeaderboardState.Failed ? "daily.board_failed"
                : page.State == LeaderboardState.Online ? (shown == 0 ? "daily.board_empty" : "daily.board_online")
                : page.Me != null ? "daily.board_offline" : "daily.board_offline_none");
        }

        private void SetRow(int i, LeaderboardEntry e)
        {
            Theme theme = Theme.Current;
            _rows[i].SetActive(true);
            _rowBacks[i].color = e.IsMe ? theme.colors.sel : theme.colors.paper2;
            _ranks[i].text = e.Rank > 0 ? e.Rank.ToString() : "–";
            _names[i].text = e.IsMe || string.IsNullOrEmpty(e.Name) ? Strings.Get("daily.board_you") : e.Name;
            _times[i].text = TimeText.Elapsed(e.Seconds);
        }
    }
}
