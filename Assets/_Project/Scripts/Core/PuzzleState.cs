using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    public enum Tool { Place, Pencil, Mark, Eraser }

    public enum ActionResult
    {
        Done,
        Nothing,    // the tap changed nothing
        Occupied,   // Place on a cell that already holds someone (no overwrite, G-rule)
        Blocked,    // Place on a blocking object (L04)
        Removed,    // Place on the selected person's own cell took them back off (G20)
        EmptyCell,  // Eraser on a blank cell: nothing there to erase (the screen says the Eraser is on)
        Swapped     // a person dragged on the board onto another suspect: the two traded cells
    }

    // One play-through of a case: placements, pencil notes, player X marks and undo.
    // No checking while placing (L13); Submit judges the whole board. Kept when the app goes away (ToSaved, G29).
    public sealed class PuzzleState
    {
        private struct Snapshot
        {
            public Dictionary<string, Pos> At;
            public HashSet<Pos> Marks;
            public Dictionary<Pos, List<string>> Notes;
        }

        private readonly HashSet<Pos> _marks = new HashSet<Pos>();
        private readonly Dictionary<Pos, List<string>> _notes = new Dictionary<Pos, List<string>>();
        private readonly Stack<Snapshot> _undo = new Stack<Snapshot>();

        public Board Board { get; }
        public CaseData Case => Board.Case;
        public Placement Placement { get; private set; }
        public bool AutoMark { get; set; } = true; // Settings toggle, on by default

        public event Action Changed;

        // The body is found where the case says: the victim starts on the board and stays there.
        public PuzzleState(CaseData data)
        {
            Board = new Board(data);
            Placement = new Placement(Board);
            VictimId = data.VictimId;
            VictimAt = FindVictimCell(data);
            Placement.Set(VictimId, VictimAt);
        }

        public string VictimId { get; }
        public Pos VictimAt { get; }

        public bool AllPlaced => Placement.Count == Case.Suspects.Length;

        // People the player has put on the board (the victim does not count).
        public int PlayerPlaced => Placement.Count - 1;

        public static Pos FindVictimCell(CaseData data)
        {
            foreach (PlacementData p in data.Solution)
                if (p.CharacterId == data.VictimId) return new Pos(p.Row, p.Col);
            throw new InvalidOperationException($"Case {data.CaseId} has no victim in its solution");
        }
        public bool CanUndo => _undo.Count > 0;

        // Hint facts shown so far, in the case's order (tab Hint). Undo does not take them back; leaving the case does.
        public int HintsShown { get; private set; }
        public int HintCount => Case.Hints?.Length ?? 0;
        public bool HasMoreHints => HintsShown < HintCount;
        public ClueData Hint(int i) => Case.Hints[i];

        public ClueData RevealHint() => HasMoreHints ? Case.Hints[HintsShown++] : null;

        public bool IsPlaced(string id) => Placement.TryGet(id, out _);
        public string PersonAt(Pos p) => Placement.WhoIsAt(p);
        public bool HasMark(Pos p) => _marks.Contains(p);
        public IReadOnlyList<string> NotesAt(Pos p) => _notes.TryGetValue(p, out List<string> n) ? n : (IReadOnlyList<string>)Array.Empty<string>();

        // The notes worth showing: people already placed are settled, so their pencil marks elsewhere are hidden (kept,
        // and shown again if that person is taken back off the board).
        public IReadOnlyList<string> OpenNotesAt(Pos p)
        {
            if (!_notes.TryGetValue(p, out List<string> n)) return Array.Empty<string>();
            if (!n.Exists(IsPlaced)) return n;
            return n.FindAll(id => !IsPlaced(id));
        }

        // A floor cell with nothing on it: no person, no X (the player's or auto-mark's) and no pencil notes.
        public bool IsBlank(Pos p) =>
            Board.CanStand(p) && PersonAt(p) == null && !_marks.Contains(p) && !_notes.ContainsKey(p) && !HasAutoMark(p);

        // Auto X: empty standable cells in the row or column of a placed person. Computed, not stored,
        // so removing that person clears exactly the X marks they caused.
        public bool HasAutoMark(Pos p)
        {
            if (!AutoMark || !Board.CanStand(p) || PersonAt(p) != null) return false;
            foreach (Pos q in Placement.All.Values)
                if (q.Row == p.Row || q.Col == p.Col) return true;
            return false;
        }

        public ActionResult Apply(Tool tool, Pos p, string characterId)
        {
            switch (tool)
            {
                case Tool.Place: return Place(characterId, p);
                case Tool.Pencil: return ToggleNote(characterId, p);
                case Tool.Mark: return ToggleMark(p);
                default: return Erase(p);
            }
        }

        // Placing the selected person on their own cell takes them back off the board (G20).
        // Someone else's cell is refused (G21, no overwrite).
        public ActionResult Place(string id, Pos p)
        {
            if (id == null || id == VictimId) return ActionResult.Nothing;
            string there = PersonAt(p);
            if (there == id) return TakeBack(id) == ActionResult.Done ? ActionResult.Removed : ActionResult.Nothing;
            if (there != null) return ActionResult.Occupied;
            if (!Board.CanStand(p)) return ActionResult.Blocked;

            Save();
            Placement.Set(id, p); // moves the person if they were already on the board
            _marks.Remove(p);
            Changed?.Invoke();
            return ActionResult.Done;
        }

        // A person dragged across the board (G33, board drag). To a free cell it is a Place that moves them. Onto another
        // suspect the two trade cells: both stay on the board, so nobody is overwritten (G21 still holds for Place).
        // Onto the victim or an object it is refused like Place. One undo step either way.
        public ActionResult Move(string id, Pos to)
        {
            if (id == null || id == VictimId || !Placement.TryGet(id, out Pos from) || from.Equals(to)) return ActionResult.Nothing;
            string there = PersonAt(to);
            if (there == null) return Place(id, to);
            if (there == VictimId) return ActionResult.Occupied;
            Save();
            Placement.Set(id, to);
            Placement.Set(there, from);
            Changed?.Invoke();
            return ActionResult.Swapped;
        }

        public ActionResult ToggleNote(string id, Pos p)
        {
            if (id == null || PersonAt(p) != null || !Board.CanStand(p)) return ActionResult.Nothing;
            Save();
            if (!_notes.TryGetValue(p, out List<string> list)) _notes[p] = list = new List<string>();
            if (!list.Remove(id)) list.Add(id);
            if (list.Count == 0) _notes.Remove(p);
            Changed?.Invoke();
            return ActionResult.Done;
        }

        public ActionResult ToggleMark(Pos p)
        {
            if (PersonAt(p) != null || !Board.CanStand(p)) return ActionResult.Nothing;
            Save();
            if (!_marks.Remove(p)) _marks.Add(p);
            Changed?.Invoke();
            return ActionResult.Done;
        }

        // Takes a placed person off the board. Undoable.
        public ActionResult TakeBack(string id)
        {
            if (id == null || id == VictimId || !IsPlaced(id)) return ActionResult.Nothing;
            Save();
            Placement.Remove(id);
            Changed?.Invoke();
            return ActionResult.Done;
        }

        // Removes the person on the cell, or else its X mark and notes. A blank cell says so (EmptyCell); anything else
        // it cannot touch (the victim, an object, an auto X) is Nothing.
        public ActionResult Erase(Pos p)
        {
            string who = PersonAt(p);
            if (who == VictimId) return ActionResult.Nothing;
            if (who == null && !_marks.Contains(p) && !_notes.ContainsKey(p))
                return IsBlank(p) ? ActionResult.EmptyCell : ActionResult.Nothing;
            Save();
            if (who != null) Placement.Remove(who);
            else
            {
                _marks.Remove(p);
                _notes.Remove(p);
            }
            Changed?.Invoke();
            return ActionResult.Done;
        }

        public void Undo()
        {
            if (_undo.Count == 0) return;
            Snapshot s = _undo.Pop();
            Placement = new Placement(Board);
            foreach (KeyValuePair<string, Pos> kv in s.At) Placement.Set(kv.Key, kv.Value);
            _marks.Clear();
            _marks.UnionWith(s.Marks);
            _notes.Clear();
            foreach (KeyValuePair<Pos, List<string>> kv in s.Notes) _notes[kv.Key] = new List<string>(kv.Value);
            Changed?.Invoke();
        }

        // Submits made on this board (kept with a saved board), for analytics.
        public int Submits { get; private set; }

        public List<Violation> Submit()
        {
            Submits++;
            return SubmitChecker.Check(Board, Placement);
        }

        // The board as it stands, kept when the app goes to the background (ResumeService).
        public SavedBoard ToSaved(float seconds)
        {
            var b = new SavedBoard { CaseId = Case.CaseId, HintsShown = HintsShown, Submits = Submits, Seconds = seconds };
            foreach (KeyValuePair<string, Pos> kv in Placement.All)
                if (kv.Key != VictimId) b.People.Add(Saved(kv.Key, kv.Value));
            foreach (Pos p in _marks) b.Marks.Add(Saved("", p));
            foreach (KeyValuePair<Pos, List<string>> kv in _notes)
                foreach (string id in kv.Value) b.Notes.Add(Saved(id, kv.Key));
            return b;
        }

        // Puts a saved board back through the usual rules, so anything that no longer fits the case is dropped.
        // Starts with no undo history.
        public void Restore(SavedBoard b)
        {
            foreach (PlacementData p in b.People)
                if (IsSuspect(p.CharacterId) && Board.InBounds(p.Row, p.Col)) Place(p.CharacterId, new Pos(p.Row, p.Col));
            foreach (PlacementData p in b.Marks)
            {
                var at = new Pos(p.Row, p.Col);
                if (Board.InBounds(p.Row, p.Col) && Board.CanStand(at) && PersonAt(at) == null) _marks.Add(at);
            }
            // Notes may sit under a placed person (they show again if that person is taken off), so they go in directly.
            foreach (PlacementData p in b.Notes)
            {
                var at = new Pos(p.Row, p.Col);
                if (!IsSuspect(p.CharacterId) || p.CharacterId == VictimId || !Board.InBounds(p.Row, p.Col) || !Board.CanStand(at)) continue;
                if (!_notes.TryGetValue(at, out List<string> list)) _notes[at] = list = new List<string>();
                if (!list.Contains(p.CharacterId)) list.Add(p.CharacterId);
            }
            HintsShown = Math.Max(0, Math.Min(b.HintsShown, HintCount));
            Submits = Math.Max(0, b.Submits);
            _undo.Clear();
            Changed?.Invoke();
        }

        private bool IsSuspect(string id)
        {
            foreach (SuspectData s in Case.Suspects)
                if (s.CharacterId == id) return true;
            return false;
        }

        private static PlacementData Saved(string id, Pos p) => new PlacementData { CharacterId = id, Row = p.Row, Col = p.Col };

        // A clue is struck through once everyone it names is on the board, right or wrong (R04).
        // The victim is always placed, so "alone with someone" (C08) is done once someone has joined their room.
        // A head count for a room names nobody (C12, C24): it is done once everyone is on the board.
        public bool IsClueDone(ClueData clue)
        {
            foreach (string id in clue.Characters(VictimId))
                if (!IsPlaced(id)) return false;
            foreach (CluePart part in clue.Parts)
            {
                if (part.Kind == ClueType.VictimAlone && Placement.CountInRoom(Board.RoomOf(VictimAt)) < 2) return false;
                if (part.Kind == ClueType.RoomCount && !AllPlaced) return false;
            }
            return true;
        }

        private void Save()
        {
            var notes = new Dictionary<Pos, List<string>>();
            foreach (KeyValuePair<Pos, List<string>> kv in _notes) notes[kv.Key] = new List<string>(kv.Value);
            var at = new Dictionary<string, Pos>();
            foreach (KeyValuePair<string, Pos> kv in Placement.All) at[kv.Key] = kv.Value;
            _undo.Push(new Snapshot
            {
                At = at,
                Marks = new HashSet<Pos>(_marks),
                Notes = notes
            });
        }
    }
}
