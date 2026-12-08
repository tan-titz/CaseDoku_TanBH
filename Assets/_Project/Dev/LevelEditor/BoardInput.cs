using System;
using CaseDoku.Core;
using CaseDoku.Game;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CaseDoku.LevelEditor
{
    // A clear layer over the board that turns the mouse into cell events: left button paints (a drag paints every cell
    // on the way, so a fast stroke leaves no gaps), right button picks what is under the cursor, moving lights the cell.
    public class BoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        [SerializeField] private BoardView _board;

        private Pos? _last;
        private bool _painting;

        public event Action StrokeStarted;
        public event Action<Pos> Painted;
        public event Action StrokeEnded;
        public event Action<Pos> Picked;
        public event Action<Pos?> Hovered;

        public void OnPointerDown(PointerEventData e)
        {
            if (!_board.TryCellAt(e.position, e.pressEventCamera, out Pos p)) return;
            if (e.button == PointerEventData.InputButton.Right) { Picked?.Invoke(p); return; }
            if (e.button != PointerEventData.InputButton.Left) return;
            _painting = true;
            _last = p;
            StrokeStarted?.Invoke();
            Painted?.Invoke(p);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_painting || !_board.TryCellAt(e.position, e.pressEventCamera, out Pos p)) return;
            Hovered?.Invoke(p);
            if (_last is Pos from && from.Equals(p)) return;
            foreach (Pos step in Line(_last ?? p, p)) Painted?.Invoke(step);
            _last = p;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_painting || e.button != PointerEventData.InputButton.Left) return;
            _painting = false;
            _last = null;
            StrokeEnded?.Invoke();
        }

        public void OnPointerMove(PointerEventData e)
        {
            if (_painting) return;
            Hovered?.Invoke(_board.TryCellAt(e.position, e.enterEventCamera, out Pos p) ? p : (Pos?)null);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!_painting) Hovered?.Invoke(null);
        }

        // Cells from a (exclusive) to b (inclusive), stepping one cell at a time.
        private static System.Collections.Generic.IEnumerable<Pos> Line(Pos a, Pos b)
        {
            int dr = b.Row - a.Row, dc = b.Col - a.Col;
            int steps = Mathf.Max(Mathf.Abs(dr), Mathf.Abs(dc));
            for (int i = 1; i <= steps; i++)
                yield return new Pos(a.Row + Mathf.RoundToInt(dr * (float)i / steps), a.Col + Mathf.RoundToInt(dc * (float)i / steps));
        }
    }
}
