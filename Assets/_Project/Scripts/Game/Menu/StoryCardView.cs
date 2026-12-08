using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // One story in S02: folder tab with the name, cover, solved/total pill; locked stories are dimmed with a padlock
    // and say what opens them. A story that is not out yet gets a COMING SOON stamp and no pill.
    public class StoryCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private Image _cover;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TextMeshProUGUI _progress;
        [SerializeField] private TextMeshProUGUI _lockedText;
        [SerializeField] private GameObject _soonStamp;

        public void Setup(StoryData story, bool open, int solved, int total, string previousName, Action<StoryData> onTap)
        {
            _name.text = story.Name.Get(Locale.Current).ToUpperInvariant();
            _cover.sprite = Theme.Current.Cover(story.Cover);
            _progress.text = $"{solved}/{total}";
            _lock.SetActive(!open);
            _lockedText.gameObject.SetActive(!open);
            _soonStamp.SetActive(story.ComingSoon);
            _progress.transform.parent.gameObject.SetActive(!story.ComingSoon);
            if (story.ComingSoon) _lockedText.text = Strings.Get("story.coming_soon");
            else if (!open) _lockedText.text = Strings.Format("story.locked", story.UnlockCasesRequired, previousName);
            _button.interactable = open;
            _button.onClick.RemoveAllListeners();
            _button.OnClicked(() => onTap(story));
        }
    }
}
