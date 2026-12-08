using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // One line of the clue notebook: faces of the people it names, then the sentence.
    // Yellow when it names the selected chip (R05); struck through and faded once all of them are placed (R04).
    // The strike is drawn as one ink line per text line, so on the game screen it can run across like a pen (step 9b).
    public class ClueRowView : MonoBehaviour
    {
        public const float MinHeight = 84f;
        public const float MarginX = 110f;   // the notebook's red margin line, in row coordinates
        public const float TextLeft = 132f;  // where the sentence starts, right of the margin
        private const float OneFace = 62f, TwoFaces = 52f;

        [SerializeField] private Image _highlight;
        [SerializeField] private Image[] _faces;
        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private LayoutElement _layout;

        private string _sentence;
        private bool _done;
        private readonly List<RectTransform> _strikes = new List<RectTransform>();
        private readonly List<string> _characters = new List<string>();

        public ClueData Clue { get; private set; }

        public void Setup(ClueData clue, Board board)
        {
            Clue = clue;
            _characters.Clear();
            _characters.AddRange(clue.Characters(board.Case.VictimId));
            // One face sits centred left of the margin; two share the space, slightly smaller.
            int count = Mathf.Min(_characters.Count, _faces.Length);
            for (int i = 0; i < _faces.Length; i++)
            {
                bool on = i < count;
                var disc = (RectTransform)_faces[i].transform.parent;
                disc.gameObject.SetActive(on);
                if (!on) continue;
                _faces[i].sprite = Theme.Current.Character(_characters[i]);
                float size = count > 1 ? TwoFaces : OneFace;
                disc.sizeDelta = new Vector2(size, size);
                disc.anchoredPosition = new Vector2(count > 1 ? 31f + i * 36f : 47f, 0f);
            }

            _done = false;
            _group.alpha = 1f;
            foreach (RectTransform s in _strikes) s.gameObject.SetActive(false);
            _sentence = ClueText.Build(clue, board, Locale.Current);
            _text.text = _sentence;
            float width = _text.rectTransform.rect.width;
            float textHeight = _text.GetPreferredValues(_sentence, width > 0 ? width : 780f, 0f).y;
            _layout.preferredHeight = Mathf.Max(MinHeight, textHeight + 30f);
        }

        public bool Mentions(string characterId) => characterId != null && _characters.Contains(characterId);

        public void Render(bool selected, bool done, bool animate = false)
        {
            _highlight.enabled = selected;
            // Unchanged rows are left alone: a fade or strike still running is not cut short, and the text is not
            // measured again on every tap.
            if (done == _done) return;
            _done = done;
            float alpha = done ? 0.45f : 1f;
            _group.DOKill();
            if (animate) _group.DOFade(alpha, 0.3f).SetDelay(done ? 0.15f : 0f).LinkTo(_group);
            else _group.alpha = alpha;
            if (done) Strike(animate);
            else foreach (RectTransform s in _strikes) s.gameObject.SetActive(false);
            // Done: the faces of the people it names give a little nod as the line is struck.
            if (done && animate)
                for (int i = 0; i < _faces.Length; i++)
                    if (_faces[i].transform.parent.gameObject.activeSelf)
                        UiFx.Squash(_faces[i].transform.parent).SetDelay(0.1f + i * 0.08f);
        }

        // One line per text line, across its visible characters, a little above the baseline.
        private void Strike(bool animate)
        {
            _text.ForceMeshUpdate();
            TMP_TextInfo info = _text.textInfo;
            int used = 0;
            for (int i = 0; i < info.lineCount; i++)
            {
                TMP_LineInfo line = info.lineInfo[i];
                if (line.visibleCharacterCount == 0) continue;
                float x0 = info.characterInfo[line.firstVisibleCharacterIndex].bottomLeft.x;
                float x1 = info.characterInfo[line.lastVisibleCharacterIndex].topRight.x;
                float y = line.baseline + (line.ascender - line.baseline) * 0.32f;
                RectTransform s = StrikeLine(used++);
                s.anchoredPosition = new Vector2(x0, y);
                s.DOKill();
                s.sizeDelta = new Vector2(animate ? 0f : x1 - x0, 3f);
                if (animate) s.DOSizeDelta(new Vector2(x1 - x0, 3f), 0.22f).SetEase(Ease.OutQuad).SetDelay(i * 0.12f).LinkTo(s);
            }
            for (int i = used; i < _strikes.Count; i++) _strikes[i].gameObject.SetActive(false);
        }

        private RectTransform StrikeLine(int index)
        {
            while (_strikes.Count <= index)
            {
                var go = new GameObject("Strike", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(_text.rectTransform, false);
                rt.anchorMin = rt.anchorMax = _text.rectTransform.pivot; // text geometry is measured from the pivot
                rt.pivot = new Vector2(0f, 0.5f);
                var image = go.GetComponent<Image>();
                image.color = Theme.Current.colors.ink;
                image.raycastTarget = false;
                _strikes.Add(rt);
            }
            RectTransform line = _strikes[index];
            line.gameObject.SetActive(true);
            return line;
        }
    }
}
