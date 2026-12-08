using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // A story's name, a bar of its cases solved and a button to its plot (S19), in the Performance section of Stats.
    public class StoryProgressRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private RectTransform _fill;   // anchorMax.x is the share solved
        [SerializeField] private TextMeshProUGUI _count;
        [SerializeField] private Button _plot;

        private string _storyId;

        private void Awake() => _plot.OnClicked(() => UIManager.Instance.Show(UiName.Plot, new PlotParam { StoryId = _storyId }));

        // The bar fills from empty after `delay`.
        public void Show(string storyId, string storyName, int solved, int total, float delay)
        {
            _storyId = storyId;
            _name.text = storyName;
            _count.text = Strings.Format("stats.progress", solved, total);
            float share = total > 0 ? Mathf.Clamp01(solved / (float)total) : 0f;
            _fill.DOKill();
            _fill.anchorMax = new Vector2(0f, 1f);
            DOTween.To(() => _fill.anchorMax.x, x => _fill.anchorMax = new Vector2(x, 1f), share, 0.5f)
                .SetEase(Ease.OutCubic).SetDelay(delay).SetUpdate(true).SetLink(gameObject).SetTarget(_fill);
        }
    }
}
