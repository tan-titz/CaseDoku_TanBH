using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CaseDoku.Game
{
    // S04, dragging onto the board (G33). The window's fields and the rest of its flow: GameScreenWindow.cs.
    public partial class GameScreenWindow
    {
        private string _dragId;     // the person being dragged, if any
        private Pos? _dragFrom;     // picked up off this cell (a board drag); null for a chip
        private int _dragPointer;
        private Camera _dragCamera;

        // ── Drag a chip onto the board ──
        // Tapping still works as before. A drag picks the chip up as a token that floats above the finger; the cell under
        // the token lights up, and letting go there applies the chip: Pencil pencils them in, every other tool places
        // them (moving them if they were already on the board). Let go off the board and nothing happens.
        // ── Drag someone on the board ──
        // A person the player placed can be picked up off their cell, whatever the tool: dropped on a free cell they
        // move, dropped on another suspect the two swap places (the target lights yellow). The victim never moves, and
        // letting go off the board or back on their own cell leaves them where they were.

        private bool CanDrag => !_finishing && _state != null && _dragId == null && !Guided;

        public bool BeginChipDrag(string characterId, PointerEventData e)
        {
            if (!CanDrag || characterId == _state.VictimId) return false;
            StartDrag(characterId, null, e);
            return true;
        }

        public bool CanDragCell(Pos p)
        {
            if (!CanDrag) return false;
            string who = _state.PersonAt(p);
            return who != null && who != _state.VictimId;
        }

        public bool BeginCellDrag(Pos p, PointerEventData e)
        {
            if (!CanDragCell(p)) return false;
            StartDrag(_state.PersonAt(p), p, e);
            _board.Lift(p);
            return true;
        }

        private void StartDrag(string characterId, Pos? from, PointerEventData e)
        {
            SkipIntro();
            if (_selected != characterId) SelectChip(characterId);
            _dragId = characterId;
            _dragFrom = from;
            _dragPointer = e.pointerId;
            _dragCamera = e.pressEventCamera;
            _ghostFace.sprite = Theme.Current.Character(characterId);
            _ghost.gameObject.SetActive(true);
            _ghost.SetAsLastSibling();
            _ghost.DOKill();
            _ghostGroup.DOKill();
            _ghostGroup.alpha = 1f;
            _ghost.localScale = Vector3.one * 0.6f;
            _ghost.DOScale(1f, 0.15f).SetEase(Ease.OutBack).LinkTo(_ghost);
            MoveGhost(e.position);
        }

        public void DragToken(PointerEventData e)
        {
            if (_dragId != null && e.pointerId == _dragPointer) MoveGhost(e.position);
        }

        public void EndTokenDrag(PointerEventData e)
        {
            if (_dragId == null || e.pointerId != _dragPointer) return;
            MoveGhost(e.position);
            string id = _dragId;
            Pos? from = _dragFrom;
            bool onBoard = GhostCell(out Pos cell);
            CancelDrag();
            if (!onBoard || _finishing) return;
            if (from is Pos start)
            {
                DropFromBoard(id, start, cell);
                return;
            }
            Tool tool = _tool == Tool.Pencil ? Tool.Pencil : Tool.Place;
            // Dropping someone where they already stand, or a pencil mark that is already there, changes nothing
            // (a tap there would take it away again; a drag only ever adds).
            if (tool == Tool.Place && _state.PersonAt(cell) == id) { _board.Nudge(cell); return; }
            if (tool == Tool.Pencil && Contains(_state.NotesAt(cell), id)) { _board.Press(cell); return; }
            ApplyAt(tool, cell, id);
        }

        private void DropFromBoard(string id, Pos start, Pos cell)
        {
            if (cell.Equals(start)) { _board.Nudge(cell); return; }
            _board.RippleFrom = cell;
            ActionResult result = _state.Move(id, cell);
            _board.RippleFrom = null;
            ShowResult(result, cell, Tool.Place);
            if (result == ActionResult.Swapped) _board.Press(start);
        }

        // The other suspect a drop on this cell would swap with (board drags only).
        private bool WouldSwap(Pos cell)
        {
            if (_dragFrom == null) return false;
            string who = _state.PersonAt(cell);
            return who != null && who != _dragId && who != _state.VictimId;
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            foreach (string s in list)
                if (s == id) return true;
            return false;
        }

        private void MoveGhost(Vector2 screen)
        {
            var parent = (RectTransform)_ghost.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, _dragCamera, out Vector2 local))
                _ghost.localPosition = new Vector3(local.x, local.y + GhostLift, 0f);
            bool over = GhostCell(out Pos cell);
            _board.Hover(over ? cell : (Pos?)null, over && WouldSwap(cell));
        }

        // The cell under the token's centre (what the player sees), not under the finger.
        private bool GhostCell(out Pos cell)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(_dragCamera, _ghost.position);
            return _board.TryCellAt(screen, _dragCamera, out cell);
        }

        private void CancelDrag()
        {
            if (_board != null)
            {
                _board.Hover(null);
                _board.Lift(null);
            }
            if (_dragId == null) return;
            _dragId = null;
            _dragFrom = null;
            _ghost.DOKill();
            _ghostGroup.DOKill();
            _ghostGroup.DOFade(0f, 0.12f).OnComplete(() => _ghost.gameObject.SetActive(false)).LinkTo(_ghostGroup);
        }
    }
}
