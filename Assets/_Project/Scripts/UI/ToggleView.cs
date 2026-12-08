using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // Skin A switch: ink track with a yellow knob on the right when on; pale track, cream knob on the left when off.
    public class ToggleView : MonoBehaviour
    {
        private const float KnobTravel = 44f;

        [SerializeField] private Button _button;
        [SerializeField] private Image _track;
        [SerializeField] private Image _knob;
        [SerializeField] private Color _trackOn;
        [SerializeField] private Color _trackOff;
        [SerializeField] private Color _knobOn;
        [SerializeField] private Color _knobOff;

        private bool _on;
        private Action<bool> _changed;

        public void Init(bool on, Action<bool> changed)
        {
            _changed = changed;
            _button.OnClicked(() =>
            {
                Set(!_on, true);
                _changed?.Invoke(_on);
            });
            Set(on, false);
        }

        public void Set(bool on, bool animate)
        {
            _on = on;
            _track.color = on ? _trackOn : _trackOff;
            _knob.color = on ? _knobOn : _knobOff;
            float x = on ? KnobTravel / 2f : -KnobTravel / 2f;
            RectTransform knob = _knob.rectTransform;
            knob.DOKill();
            if (animate) knob.DOAnchorPosX(x, 0.15f).LinkTo(knob);
            else knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);
        }
    }
}
