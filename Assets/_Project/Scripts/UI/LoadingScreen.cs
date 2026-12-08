using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace CaseDoku.UI
{
    // S00 Loading. Lives directly in the Main scene (not an Addressable window), so it is on screen from the very
    // first frame while AppRoot gets everything ready behind it. Only shows progress; AppRoot decides the steps.
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _fill;      // anchorMax.x is the progress
        [SerializeField] private SkinText[] _texts;        // re-applied once texts and fonts are loaded
        [SerializeField] private float _fillSpeed = 2.5f;  // progress per second the bar can move
        [SerializeField] private float _fadeDuration = 0.3f;

        private float _target;
        private float _shown;

        public bool BarCaughtUp => Mathf.Approximately(_shown, _target);

        private void Awake()
        {
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
            SetBar(0f);
        }

        // Call after Theme and Strings are ready: the texts pick their localized string and font.
        public void RefreshTexts()
        {
            foreach (SkinText t in _texts) t.Refresh();
        }

        public void SetProgress(float value) => _target = Mathf.Clamp01(Mathf.Max(_target, value));

        private void Update()
        {
            if (_shown >= _target) return;
            SetBar(Mathf.MoveTowards(_shown, _target, _fillSpeed * Time.unscaledDeltaTime));
        }

        public async UniTask Hide()
        {
            _group.blocksRaycasts = false;
            Tween fade = _group.DOFade(0f, _fadeDuration).SetUpdate(true).SetLink(gameObject);
            await UniTask.WaitUntil(() => !fade.IsActive(), cancellationToken: this.GetCancellationTokenOnDestroy());
            gameObject.SetActive(false);
        }

        private void SetBar(float value)
        {
            _shown = value;
            _fill.anchorMax = new Vector2(value, _fill.anchorMax.y);
        }
    }
}
