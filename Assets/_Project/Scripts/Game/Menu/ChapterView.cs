using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // One chapter in the plot (S19): title with the red underline and the text, or, while locked, a lock, a muted
    // title and how many cases open it. A chapter just opened by a solve gets a NEW stamp.
    public class ChapterView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private GameObject _underline;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private TextMeshProUGUI _note;
        [SerializeField] private RectTransform _newStamp;

        private const float StampAngle = 8f;

        public Vector3 StampPosition => _newStamp.position;

        public void Show(ChapterData chapter, bool open, bool isNew)
        {
            Theme theme = Theme.Current;
            _title.text = chapter.Title.Get(Locale.Current);
            _title.color = open ? theme.colors.ink : theme.colors.muted;
            _underline.SetActive(open);
            _lock.SetActive(!open);
            _title.rectTransform.anchoredPosition = new Vector2(open ? 0f : 62f, 0f); // clear of the lock
            _text.gameObject.SetActive(open);
            _text.text = chapter.Text.Get(Locale.Current);
            _note.gameObject.SetActive(!open);
            _note.text = Strings.Format("plot.locked", chapter.UnlockCases);
            _newStamp.gameObject.SetActive(isNew);
        }

        public void PlayNew(float delay, Action onImpact) => UiFx.Stamp(_newStamp, StampAngle, delay, onImpact);
    }
}
