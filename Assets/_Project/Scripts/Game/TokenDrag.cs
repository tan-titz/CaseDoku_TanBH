using System;
using CaseDoku.Core;
using UnityEngine.EventSystems;

namespace CaseDoku.Game
{
    // Where a drag from a chip or from a board cell goes: the game screen floats a token under the finger and drops it
    // on a cell (G33). A chip places or pencils its person; someone picked up off the board moves, or swaps places.
    public interface ITokenDrag
    {
        bool BeginChipDrag(string characterId, PointerEventData e); // false: this chip cannot be dragged now
        bool CanDragCell(Pos p);                                    // asked on press: false keeps a sloppy tap a tap
        bool BeginCellDrag(Pos p, PointerEventData e);              // the person on that cell is picked up
        void DragToken(PointerEventData e);
        void EndTokenDrag(PointerEventData e);
    }

    // The press, drag and release bookkeeping that chips and board cells share. One drag at a time, followed by its
    // pointer id. Unity still sends a click when a drag ends on the object it started from; that click is swallowed,
    // so the flag stays up until the next press.
    public sealed class DragRelay
    {
        private bool _dragging;
        private int _pointer;

        public bool SwallowClick => _dragging;

        public void Press() => _dragging = false;

        // begin asks the screen to start the drag; refused, the rest of this drag is dropped.
        public void Begin(PointerEventData e, Func<bool> begin)
        {
            if (_dragging || !begin())
            {
                e.pointerDrag = null;
                return;
            }
            _dragging = true;
            _pointer = e.pointerId;
        }

        public bool Owns(PointerEventData e) => _dragging && e.pointerId == _pointer;
    }
}
