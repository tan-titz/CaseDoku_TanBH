using CaseDoku.Core;
using DG.Tweening;
using UnityEngine;

namespace CaseDoku.UI
{
    // Which layer of the UI root a window is created under.
    public enum UiLayer
    {
        Window, // full-screen screens
        Popup   // dialogs on top; the game counts as paused while one is open
    }

    // Base class for every UI screen and popup.
    // All windows inherit from this - never put UI logic directly on a raw MonoBehaviour.
    //
    // A window is created once and reused. Two phases:
    //   OnInit - once, after the prefab is instantiated: bind button listeners here.
    //   OnShow - every time it opens: fill in the data here.
    public abstract class UIBaseWindow : MonoBehaviour
    {
        [Header("Base Window")]
        [SerializeField] private UiName _uiName;
        [SerializeField] private UiLayer _layer;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private RectTransform _panel;          // the part that animates; the whole window when empty
        [SerializeField] private UiAnimationType _animation;
        [SerializeField] private float _animationDuration = 0.2f;

        private bool _isOpen;
        private Tween _transition;

        public UiName UiName => _uiName;
        public UiLayer Layer => _layer;

        // Shared app services, handed over by UIManager when the window is created.
        protected AppServices Services { get; private set; }

        private RectTransform Panel => _panel != null ? _panel : (RectTransform)transform;

        // ── Driven by UIManager ────────────────────────────────────────────

        public void Init(AppServices services)
        {
            Services = services;
            OnInit();
        }

        public void Show(object param = null)
        {
            KillTransition();
            _isOpen = true;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            UiAnimations.Reset(Panel, _canvasGroup);
            SetInteractable(true);
            if (_layer == UiLayer.Popup) SoundPlayer.Play(Sfx.PopupOpen);

            OnShow(param);

            _transition = UiAnimations.Get(_animation)?.PlayShow(Panel, _canvasGroup, _animationDuration);
        }

        public void Hide()
        {
            if (!_isOpen) return;
            _isOpen = false;

            KillTransition();
            if (_layer == UiLayer.Popup) SoundPlayer.Play(Sfx.PopupClose);
            OnHide();

            Tween closing = UiAnimations.Get(_animation)?.PlayClose(Panel, _canvasGroup, _animationDuration);
            if (closing == null)
            {
                gameObject.SetActive(false);
                return;
            }

            // Still blocks taps while it closes, but its own buttons no longer react.
            SetInteractable(false);
            _transition = closing.OnComplete(() => gameObject.SetActive(false));
        }

        // ── Lifecycle hooks ────────────────────────────────────────────────

        // Called once after the prefab is instantiated. Bind listeners and cache components here.
        protected virtual void OnInit() { }

        // Called every time this window is shown. 'param' carries optional data.
        protected virtual void OnShow(object param) { }

        // Called every time this window is closed, before its closing animation.
        protected virtual void OnHide() { }

        // Called when the mobile back button is pressed while this window is on top.
        // Override to customise: e.g. open a "quit?" confirm dialog instead of just closing.
        public virtual void OnBack()
        {
            UIManager.Instance.Hide(UiName);
        }

        // ── Internals ──────────────────────────────────────────────────────

        private void KillTransition()
        {
            _transition?.Kill();
            _transition = null;
        }

        private void SetInteractable(bool value)
        {
            if (_canvasGroup != null)
                _canvasGroup.interactable = value;
        }
    }
}
