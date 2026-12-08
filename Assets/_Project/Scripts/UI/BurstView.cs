using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.UI
{
    // A puff of paper bits (slips, curled ribbons and paper stars from ArtSource/tools/export_unity_art.py make_fx,
    // tinted to the skin's colours) flying out from a point, then falling, spinning and fading (Art_Style §10).
    // Sits on a full-screen rect above the screen's content; the pieces are pooled.
    public class BurstView : MonoBehaviour
    {
        private const int MaxPieces = 18;
        private static readonly string[] Shapes = { "fx_slip", "fx_curl", "fx_star" };

        private readonly Stack<Image> _pool = new Stack<Image>();
        private RectTransform _rect;

        // reach: about how far the pieces fly (about the size of the stamp that throws them).
        public void Play(Vector3 worldPosition, int count, float reach)
        {
            Theme theme = Theme.Current;
            if (theme == null) return;
            if (_rect == null) _rect = (RectTransform)transform;
            Color[] colors = { theme.colors.sel, theme.colors.accent, theme.colors.green, theme.colors.blue, theme.colors.heart };

            Vector2 center = _rect.InverseTransformPoint(worldPosition);
            count = Mathf.Min(count, MaxPieces);
            float step = 360f / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                float angle = (step * i + Random.Range(-step, step) * 0.4f) * Mathf.Deg2Rad;
                Vector2 to = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Random.Range(0.55f, 1f) * reach);
                Spawn(center, to, colors[Random.Range(0, colors.Length)], theme.Ui(Shapes[i % Shapes.Length]), reach);
            }
        }

        private void Spawn(Vector2 from, Vector2 to, Color color, Sprite sprite, float reach)
        {
            Image image = Get();
            RectTransform rt = image.rectTransform;
            float size = Mathf.Clamp(reach * 0.2f, 18f, 40f);
            image.sprite = sprite;
            image.color = color;
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = from;
            rt.localScale = Vector3.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            float duration = Random.Range(0.55f, 0.8f);
            float fall = reach * 0.6f;
            DOTween.Sequence()
                .Insert(0f, rt.DOScale(1f, duration * 0.25f).SetEase(Ease.OutBack))
                .Insert(0f, DOVirtual.Float(0f, 1f, duration, t =>
                {
                    float k = 1f - (1f - t) * (1f - t) * (1f - t);
                    rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k) + Vector2.down * (fall * t * t);
                }).SetEase(Ease.Linear))
                .Insert(0f, rt.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-300f, 300f)), duration, RotateMode.LocalAxisAdd))
                .Insert(duration * 0.6f, image.DOFade(0f, duration * 0.4f))
                .SetUpdate(true)
                .SetLink(image.gameObject)
                .OnKill(() => Release(image));
        }

        private Image Get()
        {
            Image image = _pool.Count > 0 ? _pool.Pop() : Create();
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
            return image;
        }

        private Image Create()
        {
            var go = new GameObject("Piece", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        private void Release(Image image)
        {
            if (image == null) return;
            image.gameObject.SetActive(false);
            _pool.Push(image);
        }
    }
}
