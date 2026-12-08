using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    public class ConfirmParam
    {
        public string Title;
        public string Body;
        public string Ok;
        public string Cancel;   // null: a notice with one OK button (S24 messages)
        public Action OnOk;
    }

    // Yes/no popup (S17 "Leave the case?"). Ok is the red button; Cancel, X and Back just close it. Without a Cancel
    // text it is a notice: one ink OK button in the middle.
    public class ConfirmDialog : UIBaseWindow
    {
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _body;
        [SerializeField] private Button _ok;
        [SerializeField] private TextMeshProUGUI _okLabel;
        [SerializeField] private Button _cancel;
        [SerializeField] private TextMeshProUGUI _cancelLabel;
        [SerializeField] private Button _close;

        private Action _onOk;
        private Vector2 _okPos;
        private Sprite _okSprite;

        protected override void OnInit()
        {
            var ok = (RectTransform)_ok.transform;
            _okPos = ok.anchoredPosition;
            _okSprite = _ok.image.sprite;
            _ok.OnClicked(() =>
            {
                Action action = _onOk;
                UIManager.Instance.Hide(UiName);
                action?.Invoke();
            });
            _cancel.OnClicked(() => UIManager.Instance.Hide(UiName));
            _close.OnClicked(() => UIManager.Instance.Hide(UiName));
        }

        protected override void OnShow(object param)
        {
            var p = (ConfirmParam)param;
            _title.text = p.Title;
            _body.text = p.Body;
            _okLabel.text = p.Ok;
            _onOk = p.OnOk;
            bool notice = p.Cancel == null;
            _cancel.gameObject.SetActive(!notice);
            if (!notice) _cancelLabel.text = p.Cancel;
            var ok = (RectTransform)_ok.transform;
            var panel = (RectTransform)ok.parent;
            // buttons are anchored to the panel's left edge; their pivot may be centred (ButtonPress)
            ok.anchoredPosition = notice ? new Vector2((panel.rect.width - ok.rect.width) / 2f + ok.pivot.x * ok.rect.width, _okPos.y) : _okPos;
            _ok.image.sprite = notice ? Theme.Current.Ui("btn_primary") : _okSprite;
        }
    }
}
