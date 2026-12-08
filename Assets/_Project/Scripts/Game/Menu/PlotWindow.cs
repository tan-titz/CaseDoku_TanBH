using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class PlotParam
    {
        public string StoryId;
        public int NewChapter = -1; // just opened by a solve: it pops with a NEW stamp
    }

    // S19 a story's plot (tab Nội dung N06): the cover, then its chapters; a chapter opens when enough of the story's
    // cases are solved, and a locked one says how many. Full screen on the popup layer: it opens after Solved (queued)
    // and from the Performance rows in Stats.
    public class PlotWindow : UIBaseWindow
    {
        [SerializeField] private Button _back;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private Image _cover;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private ChapterView _chapterTemplate;
        [SerializeField] private TextMeshProUGUI _none;
        [SerializeField] private Button _close;
        [SerializeField] private BurstView _burst;

        private readonly List<ChapterView> _chapters = new List<ChapterView>();

        protected override void OnInit()
        {
            _back.OnClicked(OnBack);
            _close.OnClicked(OnBack);
            _chapterTemplate.gameObject.SetActive(false);
        }

        protected override void OnShow(object param)
        {
            var p = (PlotParam)param;
            StoryData story = Services.Stories.Library.Story(p.StoryId);
            if (story == null) return;
            _title.text = Strings.Format("plot.title", story.Name.Get(Locale.Current).ToUpperInvariant());
            _cover.sprite = Theme.Current.Cover(story.Cover);

            ChapterData[] chapters = story.Chapters ?? new ChapterData[0];
            int solved = Services.Stories.SolvedCount(story.StoryId);
            _none.gameObject.SetActive(chapters.Length == 0);
            while (_chapters.Count < chapters.Length)
                _chapters.Add(Instantiate(_chapterTemplate, _scroll.content, false));
            for (int i = 0; i < _chapters.Count; i++)
            {
                bool on = i < chapters.Length;
                _chapters[i].gameObject.SetActive(on);
                if (on) _chapters[i].Show(chapters[i], solved >= chapters[i].UnlockCases, i == p.NewChapter);
            }
            _scroll.verticalNormalizedPosition = 1f;
            UiFx.Stagger(_chapters, 0.15f, 0.08f, 0.3f, 0.85f);

            if (p.NewChapter >= 0 && p.NewChapter < chapters.Length)
                _chapters[p.NewChapter].PlayNew(0.55f, () =>
                {
                    SoundPlayer.Play(Sfx.NewChapter);
                    _burst.Play(_chapters[p.NewChapter].StampPosition, 12, 220f);
                });
        }

        public override void OnBack() => UIManager.Instance.Hide(UiName);
    }
}
