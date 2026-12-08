using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S15 Tutorial: nine pages, one at a time (seven rule pages plus the clue notebook and
    // hearts). It opens right after the guided first case (GameController.AfterSolved) and from Settings. The X
    // closes it on any page; Back goes a page back, and closes it on the first page. Pages are built with their art
    // by TutorialBuilder.
    public class TutorialWindow : UIBaseWindow
    {
        [SerializeField] private RectTransform[] _pages;
        [SerializeField] private Button _back;
        [SerializeField] private Button _close;
        [SerializeField] private Button _next;
        [SerializeField] private TextMeshProUGUI _nextLabel;
        [SerializeField] private TextMeshProUGUI _counter;
        [SerializeField] private RectTransform _progressFill;

        private int _page;

        protected override void OnInit()
        {
            _back.OnClicked(OnBack);
            _close.OnClicked(() => UIManager.Instance.Hide(UiName));
            _next.OnClicked(Next);
        }

        protected override void OnShow(object param)
        {
            Go(0, 0);
        }

        public override void OnBack()
        {
            if (_page > 0) Go(_page - 1, -1);
            else UIManager.Instance.Hide(UiName);
        }

        private void Next()
        {
            if (_page < _pages.Length - 1) Go(_page + 1, 1);
            else UIManager.Instance.Hide(UiName);
        }

        // The new page slides in from the side it comes from; the bar and the counter follow.
        private void Go(int page, int direction)
        {
            _page = page;
            for (int i = 0; i < _pages.Length; i++) _pages[i].gameObject.SetActive(i == page);
            RectTransform shown = _pages[page];
            var group = shown.GetComponent<CanvasGroup>();
            shown.DOKill();
            group.DOKill();
            shown.anchoredPosition = new Vector2(direction * 160f, 0f);
            group.alpha = direction == 0 ? 1f : 0f;
            if (direction != 0)
            {
                shown.DOAnchorPos(Vector2.zero, 0.28f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(shown.gameObject);
                group.DOFade(1f, 0.22f).SetUpdate(true).SetLink(shown.gameObject);
            }

            int n = _pages.Length;
            _counter.text = Strings.Format("tutorial.counter", page + 1, n);
            _progressFill.DOKill();
            _progressFill.DOAnchorMax(new Vector2((page + 1) / (float)n, 1f), 0.25f).SetUpdate(true).SetLink(_progressFill.gameObject);
            bool last = page == n - 1;
            _nextLabel.text = Strings.Get(last ? "tutorial.done" : "tutorial.next");
        }
    }
}
