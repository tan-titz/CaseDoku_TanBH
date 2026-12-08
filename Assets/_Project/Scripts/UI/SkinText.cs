using CaseDoku.Core;
using TMPro;
using UnityEngine;

namespace CaseDoku.UI
{
    // Put on every TextMeshPro text by the scene builder. Picks the skin font for its role and the current
    // language (the Vietnamese set has its own fonts, see Theme), and, when a key is set, the text from Strings.
    // Both follow language changes.
    [RequireComponent(typeof(TMP_Text))]
    public class SkinText : MonoBehaviour
    {
        [SerializeField] private FontRole _role = FontRole.Body;
        [SerializeField] private string _key; // empty = the text is set by code

        private TMP_Text _text;

        public FontRole Role => _role;

        private void Awake() => _text = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            Locale.Changed += Apply;
            Apply();
        }

        private void OnDisable() => Locale.Changed -= Apply;

        // Also called by views that exist before the texts and fonts are ready (the loading screen).
        public void Refresh() => Apply();

        private void Apply()
        {
            if (_text == null) _text = GetComponent<TMP_Text>(); // Refresh can come before Awake
            Theme theme = Theme.Current;
            if (theme != null)
            {
                TMP_FontAsset font = theme.Font(_role, Locale.Current);
                if (font != null && _text.font != font) _text.font = font;
            }
            if (!string.IsNullOrEmpty(_key)) _text.text = Strings.Get(_key);
        }
    }
}
