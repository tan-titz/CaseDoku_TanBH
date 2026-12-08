using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CharacterInfo = CaseDoku.Core.CharacterInfo;

namespace CaseDoku.Game
{
    // S22 "New suspect!" after Solved, first in the popup queue: the solved case's murderer joins the collection.
    // Param: the character id. Entrance: the mugshot card drops in at a slight tilt with a puff of paper.
    public class NewSuspectWindow : UIBaseWindow
    {
        private const float CardAngle = -2f;

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _card;
        [SerializeField] private Image _portrait;
        [SerializeField] private TextMeshProUGUI _number;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _story;
        [SerializeField] private Button _collection;
        [SerializeField] private Button _ok;
        [SerializeField] private BurstView _burst;

        private string _id;

        protected override void OnInit()
        {
            _ok.OnClicked(OnBack);
            _collection.OnClicked(() =>
            {
                // Open the collection first, so the next queued popup still lands on top of it.
                UIManager.Instance.Show(UiName.Collection, _id);
                OnBack();
            });
        }

        protected override void OnShow(object param)
        {
            _id = (string)param;
            CollectionService collection = Services.Collection;
            _portrait.sprite = Theme.Current.Character(_id);
            _number.text = Strings.Format("newsuspect.number", collection.Number(_id).ToString("0000"));
            _name.text = Catalog.Characters.TryGetValue(_id, out CharacterInfo c) ? c.Title.Get(Locale.Current) : _id;
            string story = collection.Get(_id)?.Story;
            StoryData data = story != null ? Services.Stories.Library.Story(story) : null;
            _story.text = data != null ? data.Name.Get(Locale.Current) : Strings.Get("collection.daily");

            UiFx.PopIn(_title.transform, 0.05f, 0.35f, 0.6f);
            _card.DOKill();
            _card.localEulerAngles = new Vector3(0f, 0f, CardAngle - 10f);
            _card.DOLocalRotate(new Vector3(0f, 0f, CardAngle), 0.4f).SetEase(Ease.OutBack).SetDelay(0.1f).LinkTo(_card);
            UiFx.PopIn(_card, 0.1f, 0.4f, 0.5f);
            DOVirtual.DelayedCall(0.4f, () =>
            {
                SoundPlayer.Play(Sfx.Unlock);
                _burst.Play(_card.position, 14, 360f);
            }, true).SetLink(gameObject);
        }

        public override void OnBack() => UIManager.Instance.Hide(UiName);
    }
}
