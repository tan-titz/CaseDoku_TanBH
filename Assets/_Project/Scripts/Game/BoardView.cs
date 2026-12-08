using System;
using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // Draws a board of any size N: ink frame, cells, grid lines and the walls between rooms (Art_Style §5).
    // Used by the game screen and, read-only, by the Failed and Solved screens. On the game screen (Animated) the cells
    // animate what changes (step 9b, Art_Style §10).
    public class BoardView : MonoBehaviour
    {
        [SerializeField] private CellView _cellPrefab;
        [SerializeField] private RectTransform _cellRoot;  // cells, then grid lines and walls on top
        [SerializeField] private Image _frame;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<(Image image, float alpha)> _lines = new List<(Image, float)>();
        private readonly List<RectTransform> _labels = new List<RectTransform>();
        private CellView[,] _cells;
        private Board _board;
        private float _pad, _cs;
        private Pos? _hover;
        private bool _hoverSwap;
        private Pos? _lifted;

        public event Action<Pos> CellTapped;

        // Where a drag that starts on a cell goes (the game screen); set before Build. Null: cells only take taps.
        public ITokenDrag Drag { get; set; }

        // A live board animates its changes; result screens show a still board.
        public bool Animated { get; set; }

        public void Build(Board board, float size)
        {
            _board = board;
            foreach (GameObject go in _spawned) Destroy(go);
            _spawned.Clear();
            _lines.Clear();

            Theme theme = Theme.Current;
            ((RectTransform)transform).sizeDelta = new Vector2(size, size);
            _frame.color = theme.colors.ink;

            int n = board.Size;
            float pad = Mathf.Round(size * 0.0125f);
            float cs = (size - pad * 2f) / n;
            _pad = pad;
            _cs = cs;
            _hover = null;
            _lifted = null;
            _cells = new CellView[n, n];

            var labelled = new HashSet<int>();
            foreach (Pos p in board.AllCells())
            {
                CellView cell = Instantiate(_cellPrefab, _cellRoot, false);
                _spawned.Add(cell.gameObject);
                Place((RectTransform)cell.transform, pad + p.Col * cs, pad + p.Row * cs, cs, cs, centered: true);

                RoomData room = board.Room(board.RoomOf(p));
                // The room name sits in the top-left corner of the room's first cell (L01).
                string label = labelled.Add(room.RoomId) ? room.Name.Get(Locale.Current) : null;
                cell.Setup(p, cs, OnCellTapped, Drag);
                cell.SetStatic(theme.Floor(room.Floor), board.ObjectAt(p), label);
                _cells[p.Row, p.Col] = cell;
            }

            Color grid = theme.colors.ink;
            grid.a = 0.22f;
            for (int i = 1; i < n; i++)
            {
                Line(pad + i * cs - 1f, pad, 2f, cs * n, grid);
                Line(pad, pad + i * cs - 1f, cs * n, 2f, grid);
            }

            float wt = Mathf.Max(4f, cs * 0.04f);
            foreach (Pos p in board.AllCells())
            {
                float x = pad + p.Col * cs, y = pad + p.Row * cs;
                if (board.WallTowards(p, 0, 1)) Line(x + cs - wt / 2f, y - wt / 2f, wt, cs + wt, theme.colors.ink);
                if (board.WallTowards(p, 1, 0)) Line(x - wt / 2f, y + cs - wt / 2f, cs + wt, wt, theme.colors.ink);
            }

            PlaceRoomLabels(board, pad, cs, wt);
        }

        // Room names go on a layer above the walls, so a long name can run on into the next cell of the same room
        // instead of being covered by it. A name never runs past the room's top row; it shrinks to fit instead.
        private void PlaceRoomLabels(Board board, float pad, float cs, float wall)
        {
            _labels.Clear();
            var layer = new GameObject("RoomLabels", typeof(RectTransform));
            layer.transform.SetParent(_cellRoot, false);
            Place((RectTransform)layer.transform, 0f, 0f, ((RectTransform)_cellRoot).rect.width, ((RectTransform)_cellRoot).rect.height);
            _spawned.Add(layer);

            float inset = wall / 2f + 4f;
            foreach (Pos p in board.AllCells())
            {
                CellView cell = _cells[p.Row, p.Col];
                if (!cell.HasRoomLabel) continue;
                int run = 1;
                while (p.Col + run < board.Size && board.RoomOf(new Pos(p.Row, p.Col + run)) == board.RoomOf(p)) run++;

                RectTransform tag = cell.RoomTag;
                tag.SetParent(layer.transform, false);
                tag.anchorMin = tag.anchorMax = tag.pivot = new Vector2(0f, 1f);
                tag.anchoredPosition = new Vector2(pad + p.Col * cs + inset, -(pad + p.Row * cs + inset));
                tag.localScale = Vector3.one;
                cell.FitRoomLabel(run * cs - inset * 2f);
                _labels.Add(tag);
            }
        }

        // Set for one render after a person is placed: new auto-mark X's ripple out from that cell.
        public Pos? RippleFrom { get; set; }

        public void Render(Func<Pos, CellLook> look)
        {
            foreach (Pos p in _board.AllCells())
            {
                float delay = RippleFrom is Pos o ? 0.035f * (Math.Abs(p.Row - o.Row) + Math.Abs(p.Col - o.Col)) : 0f;
                _cells[p.Row, p.Col].Render(look(p), Animated, delay);
            }
        }

        // The cell under a screen point (a dragged chip's token), if any. Works at any board scale.
        public bool TryCellAt(Vector2 screen, Camera cam, out Pos cell)
        {
            cell = default;
            if (_cells == null) return false;
            var root = (RectTransform)_cellRoot;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, cam, out Vector2 local)) return false;
            float x = local.x - root.rect.xMin - _pad;
            float y = root.rect.yMax - local.y - _pad;
            int n = _board.Size;
            if (x < 0f || y < 0f || x >= _cs * n || y >= _cs * n) return false;
            cell = new Pos(Mathf.FloorToInt(y / _cs), Mathf.FloorToInt(x / _cs));
            return true;
        }

        // Lights the drop target under a dragged token (null: none); yellow when the drop would swap two people.
        public void Hover(Pos? p, bool swap = false)
        {
            if (Nullable.Equals(_hover, p) && _hoverSwap == swap) return;
            if (_hover is Pos old) _cells[old.Row, old.Col].SetHover(false);
            _hover = p;
            _hoverSwap = swap;
            if (p is Pos now) _cells[now.Row, now.Col].SetHover(true, swap);
        }

        // Fades the person picked up off this cell while they are dragged (null: nobody).
        public void Lift(Pos? p)
        {
            if (Nullable.Equals(_lifted, p)) return;
            if (_lifted is Pos old) _cells[old.Row, old.Col].SetLifted(false);
            _lifted = p;
            if (p is Pos now) _cells[now.Row, now.Col].SetLifted(true);
        }

        public void Press(Pos p) => _cells[p.Row, p.Col].Press();

        public RectTransform CellRect(Pos p) => (RectTransform)_cells[p.Row, p.Col].transform;

        public void Nudge(Pos p) => _cells[p.Row, p.Col].Nudge();

        // Solved: everyone hops in a wave from the top-left corner. Returns how long it takes.
        public float Celebrate()
        {
            const float step = 0.05f;
            float last = 0f;
            foreach (Pos p in _board.AllCells())
            {
                float delay = (p.Row + p.Col) * step;
                _cells[p.Row, p.Col].Hop(delay);
                last = Mathf.Max(last, delay);
            }
            return last + 0.36f;
        }

        // Failed: the whole board jolts sideways.
        public void Jolt()
        {
            transform.DOComplete();
            transform.DOShakePosition(0.4f, new Vector3(16f, 0f, 0f), 18, 0f, false, true).LinkTo(this);
        }

        // Start of a case: cells grow in a diagonal wave from the top-left corner, then the walls and grid lines fade in
        // Returns when it ends.
        public float PlayIntro(float delay)
        {
            const float wave = 0.45f, pop = 0.28f;
            int n = _board.Size;
            float span = Mathf.Max(1f, (n - 1) * 1.6f);
            foreach (Pos p in _board.AllCells())
                UiFx.PopIn(_cells[p.Row, p.Col].transform, delay + (p.Row + p.Col * 0.6f) / span * wave, pop);
            foreach ((Image image, float alpha) in _lines)
            {
                image.DOKill();
                Color c = image.color;
                c.a = 0f;
                image.color = c;
                image.DOFade(alpha, 0.3f).SetDelay(delay + wave * 0.6f).LinkTo(image);
            }
            // Room names drop in last, like labels stuck on a finished plan.
            for (int i = 0; i < _labels.Count; i++)
                UiFx.PopIn(_labels[i], delay + wave * 0.8f + i * 0.05f, 0.25f);
            return delay + wave + pop;
        }

        // A tap during the intro jumps it to the end.
        public void FinishIntro()
        {
            if (_cells == null) return;
            foreach (CellView cell in _cells) cell.transform.DOComplete();
            foreach ((Image image, float _) in _lines) image.DOComplete();
            foreach (RectTransform label in _labels) label.DOComplete();
        }

        // Solved screen: the murderer lands again and the MURDERER tag pops.
        public void CelebrateMurderer(float delay)
        {
            foreach (CellView cell in _cells) cell.CelebrateIfMurderer(delay);
        }

        public void Shake(Pos p) => _cells[p.Row, p.Col].Shake();

        private void OnCellTapped(Pos p) => CellTapped?.Invoke(p);

        private void Line(float x, float y, float w, float h, Color color)
        {
            var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_cellRoot, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Place((RectTransform)go.transform, x, y, w, h);
            _spawned.Add(go);
            _lines.Add((image, color.a));
        }

        // x, y measured from the board's top-left corner, like the Figma skin. Cells pivot on their centre so they
        // grow and bounce in place.
        private static void Place(RectTransform rect, float x, float y, float w, float h, bool centered = false)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = centered ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = centered ? new Vector2(x + w / 2f, -y - h / 2f) : new Vector2(x, -y);
        }
    }
}
