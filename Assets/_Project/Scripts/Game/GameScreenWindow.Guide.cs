using System.Collections.Generic;
using CaseDoku.Core;
using UnityEngine;

namespace CaseDoku.Game
{
    // S04, the guided first case (F01): which tap a step lets through, and what it lights up.
    public partial class GameScreenWindow
    {
        private Guide _guide;
        private bool _guideShown;   // the current step is on screen

        // ── Guided case (F01) ──

        private bool Guided => _guide != null && !_guide.Done;

        // A tap the step does not ask for does nothing (the dim panels already stop most of them); one that it asks
        // for is let through. Before the step is on screen (the intro), nothing is.
        private bool GuideTakes(bool expected) => _guideShown && expected;

        private void NextGuideStep()
        {
            _guide.Advance();
            _guideShown = false;
            if (Guided) ShowGuideStep();
            else _guideView.Hide();
        }

        private void OnGuideContinue()
        {
            if (Guided && _guideShown && _guide.Current.Action == GuideAction.Read) NextGuideStep();
        }

        private void ShowGuideStep()
        {
            GuideStep step = _guide.Current;
            GameEvents.GuideStep(_guide.Index + 1, _guide.Steps.Count);
            if (step.Focus == GuideFocus.Clue) ScrollToClue(step.Character);
            _guideShown = true;
            string text = Strings.Get(step.TextKey);
            bool action = step.Action != GuideAction.Read;
            _guideView.Show(step.Focus == GuideFocus.Room ? RoomCells(step.Cell) : GuideTarget(step), text, action);
        }

        private List<RectTransform> RoomCells(Pos inRoom)
        {
            var cells = new List<RectTransform>();
            int room = _state.Board.RoomOf(inRoom);
            foreach (Pos p in _state.Board.AllCells())
                if (_state.Board.RoomOf(p) == room) cells.Add(_board.CellRect(p));
            return cells;
        }

        // What a step lights up. None found (a script that does not fit its case) lights nothing.
        private List<RectTransform> GuideTarget(GuideStep step)
        {
            Transform t;
            switch (step.Focus)
            {
                case GuideFocus.Cell: t = _board.CellRect(step.Cell); break;
                case GuideFocus.Chip: t = _chips.Find(c => c.CharacterId == step.Character)?.transform; break;
                case GuideFocus.Clue: t = _clues.Find(r => r.Mentions(step.Character))?.transform; break;
                case GuideFocus.Board: t = _board.transform; break;
                case GuideFocus.Notebook: t = _clueScroll.transform; break;
                default: t = _submit.transform; break;
            }
            var targets = new List<RectTransform>();
            if (t != null) targets.Add((RectTransform)t);
            return targets;
        }
    }
}
