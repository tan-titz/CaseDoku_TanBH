using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S20 "New story unlocked!" after Solved, last in the popup queue: the solve opened the next story (N05).
    // Param: the StoryData. PLAY NOW goes to its case select; Later closes. Entrance: the cover pops, a NEW CASE FILE
    // stamp slams onto it.
    public class NewStoryWindow : UIBaseWindow
    {
        private const float StampAngle = 10f;

        [SerializeField] private RectTransform _coverFrame;
        [SerializeField] private Image _cover;
        [SerializeField] private RectTransform _stamp;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _cases;
        [SerializeField] private Button _play;
        [SerializeField] private Button _later;
        [SerializeField] private BurstView _burst;

        private StoryData _story;

        protected override void OnInit()
        {
            _later.OnClicked(OnBack);
            _play.OnClicked(() =>
            {
                OnBack();
                GameController.Instance.OpenStory(_story.StoryId);
            });
        }

        protected override void OnShow(object param)
        {
            _story = (StoryData)param;
            _cover.sprite = Theme.Current.Cover(_story.Cover);
            _name.text = _story.Name.Get(Locale.Current).ToUpperInvariant();
            _cases.text = Strings.Format("newstory.cases", Services.Stories.Library.CaseCount(_story.StoryId));
            UiFx.PopIn(_coverFrame, 0.1f, 0.35f, 0.7f);
            UiFx.Stamp(_stamp, StampAngle, 0.45f, () =>
            {
                SoundPlayer.Play(Sfx.NewChapter);
                _burst.Play(_stamp.position, 14, 260f);
            });
            UiFx.Breathe(_play.transform, 1f);
        }

        public override void OnBack()
        {
            _play.transform.DOKill();
            _play.transform.localScale = Vector3.one;
            UIManager.Instance.Hide(UiName);
        }
    }
}
