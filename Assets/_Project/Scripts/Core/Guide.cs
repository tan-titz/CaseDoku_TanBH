using System.Collections.Generic;

namespace CaseDoku.Core
{
    // What the player has to do to finish a step of a guided case.
    public enum GuideAction
    {
        Read,   // read the bubble, tap anywhere to go on
        Chip,   // tap this person's chip
        Cell,   // place the selected person in this cell
        Submit  // press SUBMIT
    }

    // What the step lights up. For an action step it is also the only thing that takes taps.
    public enum GuideFocus { Cell, Room, Chip, Clue, Board, Notebook, Submit } // Room: every cell of Cell's room

    public sealed class GuideStep
    {
        public GuideAction Action;
        public GuideFocus Focus;
        public string Character; // Chip: whose chip; Clue: the first clue that names them; Cell: who goes there
        public Pos Cell;
        public string TextKey;   // the bubble's words, in the strings table
    }

    // A guided case (the first case, teacher's request 2026-11-16): a pointing hand walks the player through it one step
    // at a time and nothing else on the screen can be pressed, so the case cannot be failed or left. The screen asks
    // Expects... before acting on a tap and calls Advance once the step is done.
    public sealed class Guide
    {
        public const string FirstCaseId = "nextdoor_easy_01";

        private readonly List<GuideStep> _steps;
        public int Index { get; private set; }

        public Guide(List<GuideStep> steps) => _steps = steps;

        public IReadOnlyList<GuideStep> Steps => _steps;
        public bool Done => Index >= _steps.Count;
        public GuideStep Current => Done ? null : _steps[Index];

        public void Advance()
        {
            if (!Done) Index++;
        }

        public bool ExpectsChip(string characterId) =>
            Current is GuideStep s && s.Action == GuideAction.Chip && s.Character == characterId;

        public bool ExpectsCell(Pos p, string characterId) =>
            Current is GuideStep s && s.Action == GuideAction.Cell && s.Cell.Equals(p) && s.Character == characterId;

        public bool ExpectsSubmit => Current is GuideStep s && s.Action == GuideAction.Submit;

        // The script for a case, or null when the case has none.
        public static Guide For(CaseData c) => c != null && c.CaseId == FirstCaseId ? FirstCase(c.VictimId) : null;

        // nextdoor_easy_01: Bram on the only sofa, Fizz on the only bed, Dot beside the fridge, Nana with Dot. The
        // victim lies on the parlor rug, so Bram, alone with them in the Parlor, is the murderer.
        private static Guide FirstCase(string victim)
        {
            var steps = new List<GuideStep>
            {
                Read(GuideFocus.Cell, "guide.victim", cell: new Pos(2, 1)),
                Read(GuideFocus.Notebook, "guide.notebook"),
                Chip("bram", "guide.bram.chip"),
                Read(GuideFocus.Clue, "guide.bram.clue", "bram"),
                Cell("bram", new Pos(3, 0), "guide.bram.cell"),
                Read(GuideFocus.Board, "guide.rows"),
                Chip("fizz", "guide.fizz.chip"),
                Cell("fizz", new Pos(4, 2), "guide.fizz.cell"),
                Chip("dot", "guide.dot.chip"),
                Read(GuideFocus.Clue, "guide.dot.clue", "dot"),
                Cell("dot", new Pos(0, 3), "guide.dot.cell"),
                Chip("nana", "guide.nana.chip"),
                Cell("nana", new Pos(1, 4), "guide.nana.cell"),
                Read(GuideFocus.Clue, "guide.alone", victim),
                Read(GuideFocus.Room, "guide.murderer", cell: new Pos(3, 0)),
                new GuideStep { Action = GuideAction.Submit, Focus = GuideFocus.Submit, TextKey = "guide.submit" }
            };
            return new Guide(steps);
        }

        private static GuideStep Read(GuideFocus focus, string key, string character = null, Pos cell = default) =>
            new GuideStep { Action = GuideAction.Read, Focus = focus, TextKey = key, Character = character, Cell = cell };

        private static GuideStep Chip(string character, string key) =>
            new GuideStep { Action = GuideAction.Chip, Focus = GuideFocus.Chip, Character = character, TextKey = key };

        private static GuideStep Cell(string character, Pos cell, string key) =>
            new GuideStep { Action = GuideAction.Cell, Focus = GuideFocus.Cell, Character = character, Cell = cell, TextKey = key };
    }
}
