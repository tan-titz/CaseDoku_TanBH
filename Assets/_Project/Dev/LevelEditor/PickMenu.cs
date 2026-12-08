using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    public sealed class MenuEntry
    {
        public string Text;
        public bool Header;   // a group title (PLACE, FURNITURE, PEOPLE), not pickable
        public bool Selected; // shows a check mark
        public object Tag;

        public static MenuEntry Group(string text) => new MenuEntry { Text = text, Header = true };
        public static MenuEntry Item(string text, object tag = null, bool selected = false) =>
            new MenuEntry { Text = text, Tag = tag, Selected = selected };
    }

    // The tool's one dropdown (LE03 clue menu, case list, room kinds, people): a list under the button that opened it,
    // with group titles, a check on the current pick and an optional footer line. A click outside closes it.
    public class PickMenu : MonoBehaviour
    {
        private const float HeaderHeight = 32f, OptionHeight = 38f, MaxHeight = 640f, FooterHeight = 40f;

        [SerializeField] private GameObject _root;       // blocker + panel
        [SerializeField] private Button _blocker;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _content;
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private GameObject _headerTemplate;
        [SerializeField] private Button _optionTemplate;
        [SerializeField] private TextMeshProUGUI _footer;

        private readonly List<GameObject> _rows = new List<GameObject>();
        private Action<MenuEntry> _pick;

        public bool IsOpen => _root.activeSelf;

        private void Awake()
        {
            _blocker.onClick.AddListener(Close);
            _headerTemplate.SetActive(false);
            _optionTemplate.gameObject.SetActive(false);
            _root.SetActive(false);
        }

        public void Show(RectTransform anchor, IList<MenuEntry> entries, Action<MenuEntry> pick, string footer = null, float minWidth = 300f)
        {
            foreach (GameObject row in _rows) Destroy(row);
            _rows.Clear();
            _pick = pick;

            float y = 0f;
            foreach (MenuEntry e in entries)
            {
                GameObject row;
                if (e.Header)
                {
                    row = Instantiate(_headerTemplate, _content);
                    row.GetComponentInChildren<TextMeshProUGUI>().text = e.Text.ToUpperInvariant();
                }
                else
                {
                    Button b = Instantiate(_optionTemplate, _content);
                    row = b.gameObject;
                    row.transform.Find("Text").GetComponent<TextMeshProUGUI>().text = e.Text;
                    row.transform.Find("Check").gameObject.SetActive(e.Selected);
                    row.transform.Find("Selected").gameObject.SetActive(e.Selected);
                    MenuEntry picked = e;
                    b.onClick.AddListener(() => { Close(); _pick?.Invoke(picked); });
                }
                row.SetActive(true);
                var rect = (RectTransform)row.transform;
                float h = e.Header ? HeaderHeight : OptionHeight;
                rect.anchoredPosition = new Vector2(0f, -y);
                rect.sizeDelta = new Vector2(0f, h);
                y += h;
                _rows.Add(row);
            }
            _content.sizeDelta = new Vector2(0f, y);

            bool hasFooter = !string.IsNullOrEmpty(footer);
            _footer.gameObject.SetActive(hasFooter);
            if (hasFooter) _footer.text = footer;
            float listHeight = Mathf.Min(y, MaxHeight);
            _viewport.offsetMin = new Vector2(_viewport.offsetMin.x, hasFooter ? FooterHeight + 8f : 8f);
            float height = listHeight + 16f + (hasFooter ? FooterHeight : 0f);

            // Under the button, kept on screen.
            var canvas = (RectTransform)_root.transform;
            Vector3[] corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 bottomLeft = canvas.InverseTransformPoint(corners[0]);
            Vector2 topLeft = canvas.InverseTransformPoint(corners[1]);
            float width = Mathf.Max(minWidth, anchor.rect.width);
            Rect area = canvas.rect;
            float x = Mathf.Clamp(bottomLeft.x, area.xMin + 8f, area.xMax - width - 8f);
            float top = bottomLeft.y - 4f;
            if (top - height < area.yMin + 8f) top = Mathf.Max(topLeft.y + 4f + height, area.yMin + 8f + height);
            top = Mathf.Min(top, area.yMax - 8f);
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0f, 1f);
            _panel.sizeDelta = new Vector2(width, height);
            _panel.anchoredPosition = new Vector2(x, top);
            _content.anchoredPosition = Vector2.zero;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
        }

        public void Close() => _root.SetActive(false);
    }
}
