using System.Collections.Generic;
using CaseDoku.LevelGen;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    // CHECK (LE01, LE03): a green or red verdict bar, then one line per check and the validator's other messages.
    public class CheckPanel : MonoBehaviour
    {
        private const float LineHeight = 34f;

        [SerializeField] private Image _verdictBar;
        [SerializeField] private Image _verdictIcon;
        [SerializeField] private TextMeshProUGUI _verdict;
        [SerializeField] private RectTransform _lines;     // scroll content
        [SerializeField] private GameObject _lineTemplate; // Icon (Image), Label, Text

        private readonly List<GameObject> _spawned = new List<GameObject>();

        private void Awake() => _lineTemplate.SetActive(false);

        public void Show(CaseReport r)
        {
            Theme t = Theme.Current;
            _verdictBar.color = r.Ready ? t.colors.green : t.colors.accent;
            _verdictIcon.sprite = t.Icon(r.Ready ? "check" : "xmark");
            _verdict.text = r.Verdict;

            foreach (GameObject go in _spawned) Destroy(go);
            _spawned.Clear();
            float y = 0f;
            foreach (CheckLine line in r.Lines) y = Add(y, line.Level, line.Label, line.Text);
            foreach (string p in r.Problems) y = Add(y, CheckLevel.Error, "", p);
            foreach (string n in r.Notes) y = Add(y, CheckLevel.Warn, "", n);
            _lines.sizeDelta = new Vector2(_lines.sizeDelta.x, y);
        }

        private float Add(float y, CheckLevel level, string label, string text)
        {
            Theme t = Theme.Current;
            GameObject go = Instantiate(_lineTemplate, _lines);
            go.SetActive(true);
            _spawned.Add(go);
            var icon = go.transform.Find("Icon").GetComponent<Image>();
            icon.sprite = t.Icon(level == CheckLevel.Ok ? "check" : level == CheckLevel.Warn ? "alert" : "xmark");
            icon.color = level == CheckLevel.Ok ? t.colors.green : level == CheckLevel.Warn ? t.colors.bulb : t.colors.accent;
            var labelText = go.transform.Find("Label").GetComponent<TextMeshProUGUI>();
            var body = go.transform.Find("Text").GetComponent<TextMeshProUGUI>();
            labelText.text = label;
            body.text = text;
            body.color = level == CheckLevel.Error && label == "" ? t.colors.accent : t.colors.ink;
            // Messages without a label use the whole width and may wrap.
            var bodyRect = (RectTransform)body.transform;
            bodyRect.offsetMin = new Vector2(label == "" ? 36f : 200f, bodyRect.offsetMin.y);
            float h = Mathf.Max(LineHeight, body.GetPreferredValues(text, ((RectTransform)_lines).rect.width - (label == "" ? 36f : 200f), 0f).y + 8f);
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = new Vector2(0f, -y);
            rect.sizeDelta = new Vector2(0f, h);
            return y + h;
        }
    }
}
