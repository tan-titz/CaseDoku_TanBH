using CaseDoku.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S05 How to play: a scrolling list of rule cards, each with a small board showing that rule (HowToPlayBuilder).
    // All text is localized in the prefab (SkinText keys), so only Close and the scroll need code.
    public class HowToPlayWindow : UIBaseWindow
    {
        [SerializeField] private Button _close;
        [SerializeField] private ScrollRect _scroll;

        protected override void OnInit() => _close.OnClicked(() => UIManager.Instance.Hide(UiName));

        protected override void OnShow(object param)
        {
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f; // always open on the first rule
        }
    }
}
