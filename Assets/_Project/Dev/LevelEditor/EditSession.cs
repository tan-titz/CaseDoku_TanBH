using System.Collections.Generic;
using CaseDoku.Core;

namespace CaseDoku.LevelEditor
{
    // The case being edited: where it lives, whether it changed since the last save, and undo/redo.
    // Undo keeps whole-case snapshots (the case file text): cases are a few KB, and a snapshot can never miss a field.
    public sealed class EditSession
    {
        private const int MaxUndo = 200;

        private readonly List<string> _undo = new List<string>();
        private readonly List<string> _redo = new List<string>();
        private string _saved;   // file text at the last load or save
        private string _pending; // snapshot taken by Begin, pushed once something really changes

        public CaseData Case { get; private set; }
        public string Path { get; set; }          // null until saved (New, Duplicate, Generate)
        public bool Dirty => Snapshot() != _saved;
        public bool CanUndo => _undo.Count > 0;
        public bool CanRedo => _redo.Count > 0;

        public EditSession(CaseData c, string path, bool fromDisk)
        {
            Case = c;
            Path = path;
            _saved = fromDisk ? Snapshot() : null;
        }

        public string Snapshot() => CaseWriter.Write(Case, "\n");

        public void MarkSaved() => _saved = Snapshot();

        // Call before a change (once per drag); End records it if the case really changed.
        public void Begin() => _pending = _pending ?? Snapshot();

        public bool End()
        {
            if (_pending == null) return false;
            string before = _pending;
            _pending = null;
            if (before == Snapshot()) return false;
            _undo.Add(before);
            if (_undo.Count > MaxUndo) _undo.RemoveAt(0);
            _redo.Clear();
            return true;
        }

        public bool Undo() => Step(_undo, _redo);
        public bool Redo() => Step(_redo, _undo);

        private bool Step(List<string> from, List<string> to)
        {
            if (from.Count == 0) return false;
            to.Add(Snapshot());
            Case = Repo.Parse(from[from.Count - 1]);
            from.RemoveAt(from.Count - 1);
            return true;
        }
    }
}
