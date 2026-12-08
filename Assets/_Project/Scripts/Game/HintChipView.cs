using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;

namespace CaseDoku.Game
{
    // One revealed hint above the board: bulb icon and the fact, sized to its sentence (tab Hint H02).
    public class HintChipView : MonoBehaviour
    {
        public const float Height = 60f;
        private const float TextLeft = 58f;  // past the bulb
        private const float TextRight = 20f;

        [SerializeField] private TextMeshProUGUI _text;

        // Fills in the sentence and returns the chip's width, at most maxWidth (the text shrinks to fit).
        public float Setup(ClueData hint, Board board, float maxWidth)
        {
            _text.text = ClueText.Build(hint, board, Locale.Current);
            float width = Mathf.Ceil(_text.GetPreferredValues(_text.text, 0f, 0f).x) + TextLeft + TextRight;
            _text.enableAutoSizing = width > maxWidth;
            width = Mathf.Min(width, maxWidth);
            ((RectTransform)transform).sizeDelta = new Vector2(width, Height);
            return width;
        }

        // A hint just bought types itself out once the chip has popped in.
        public void TypeOut(float delay) => UiFx.Typewriter(_text, delay);
    }
}
