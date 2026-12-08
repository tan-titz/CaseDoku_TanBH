using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CaseDoku.Game
{
    // S04, dragging a chip onto the board (G33). The window's fields and the rest of its flow: GameScreenWindow.cs.
    public partial class GameScreenWindow
    {
        private string _dragId;     // the chip being dragged, if any
        private int _dragPointer;
        private Camera _dragCamera;

        // ── Drag a chip onto the board (G33) ──
        // Tapping still works as before. A drag picks the chip up as a token that floats above the finger; the cell under
        // the token lights up, and letting go there applies the chip: Pencil pencils them in, every other tool places
        // them (moving them if they were already on the board). Let go off the board and nothing happens.

        public bool BeginChipDrag(string characterId, PointerEventData e)
        {
            if (_finishing || _state == null || _dragId != null || characterId == _state.VictimId || Guided) return false;
            SkipIntro();
            if (_selected != characterId) SelectChip(characterId);
            _dragId = characterId;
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
            return true;
        }

        public void DragChip(PointerEventData e)
        {
            if (_dragId != null && e.pointerId == _dragPointer) MoveGhost(e.position);
        }

        public void EndChipDrag(PointerEventData e)
        {
            if (_dragId == null || e.pointerId != _dragPointer) return;
            MoveGhost(e.position);
            string id = _dragId;
            bool onBoard = GhostCell(out Pos cell);
            CancelDrag();
            if (!onBoard || _finishing) return;
            Tool tool = _tool == Tool.Pencil ? Tool.Pencil : Tool.Place;
            // Dropping someone where they already stand, or a pencil mark that is already there, changes nothing
            // (a tap there would take it away again; a drag only ever adds).
            if (tool == Tool.Place && _state.PersonAt(cell) == id) { _board.Nudge(cell); return; }
            if (tool == Tool.Pencil && Contains(_state.NotesAt(cell), id)) { _board.Press(cell); return; }
            ApplyAt(tool, cell, id);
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
            _board.Hover(GhostCell(out Pos cell) ? cell : (Pos?)null);
        }

        // The cell under the token's centre (what the player sees), not under the finger.
        private bool GhostCell(out Pos cell)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(_dragCamera, _ghost.position);
            return _board.TryCellAt(screen, _dragCamera, out cell);
        }

        private void CancelDrag()
        {
            if (_board != null) _board.Hover(null);
            if (_dragId == null) return;
            _dragId = null;
            _ghost.DOKill();
            _ghostGroup.DOKill();
            _ghostGroup.DOFade(0f, 0.12f).OnComplete(() => _ghost.gameObject.SetActive(false)).LinkTo(_ghostGroup);
        }
    }
}
