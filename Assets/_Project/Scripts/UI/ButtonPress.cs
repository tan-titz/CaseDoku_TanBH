using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // Makes a button sink a little while it is held down. The scene builder adds it to every button.
    [RequireComponent(typeof(Button))]
    public class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float PressedScale = 0.93f;
        private const float Duration = 0.08f;

        private Button _button;
        private Tween _tween;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button.interactable) ScaleTo(PressedScale);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ScaleTo(1f);
        }

        // A window can close while the finger is still down.
        private void OnDisable()
        {
            _tween?.Kill();
            transform.localScale = Vector3.one;
        }

        private void ScaleTo(float scale)
        {
            transform.DOKill(); // a press takes over from a breath or a pop on the same button
            _tween = transform.DOScale(scale, Duration).LinkTo(this);
        }
    }
}
