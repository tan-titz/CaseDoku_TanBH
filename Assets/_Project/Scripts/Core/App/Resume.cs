using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // A case left unfinished when the app went to the background: who is where, X marks, pencil notes, hints shown and
    // the time so far. CaseId "" = none (JsonUtility cannot store null here).
    [Serializable]
    public class SavedBoard
    {
        public string CaseId = "";
        public List<PlacementData> People = new List<PlacementData>(); // the victim is not saved: the case places them
        public List<PlacementData> Marks = new List<PlacementData>();  // CharacterId unused
        public List<PlacementData> Notes = new List<PlacementData>();  // CharacterId = who is noted in that cell
        public int HintsShown;
        public int Submits;     // for analytics only
        public float Seconds;

        // Nothing worth reopening the case for.
        public bool IsBlank => People.Count == 0 && Marks.Count == 0 && Notes.Count == 0 && HintsShown == 0;
    }

    // Keeps one unfinished board so a case survives the phone closing the app. Saved by the game screen when the app
    // goes to the background; cleared once the case is solved or left (leaving loses the board, G29).
    public sealed class ResumeService
    {
        private readonly ProgressStore _store;
        private readonly CaseLibrary _library;
        private readonly DailyService _daily;

        public ResumeService(ProgressStore store, CaseLibrary library, DailyService daily)
        {
            _store = store;
            _library = library;
            _daily = daily;
        }

        public SavedBoard Board => _store.Data.Unfinished;

        // The case to reopen, or null: none saved, the case no longer exists, or a Daily that is not today's any more.
        public CaseData Case
        {
            get
            {
                string id = Board.CaseId;
                if (string.IsNullOrEmpty(id)) return null;
                CaseData today = _daily.TodayCase;
                if (today != null && today.CaseId == id) return today;
                return _library.Find(id);
            }
        }

        public void Save(SavedBoard board)
        {
            _store.Data.Unfinished = board;
            _store.Save();
        }

        public void Clear()
        {
            if (string.IsNullOrEmpty(Board.CaseId)) return;
            _store.Data.Unfinished = new SavedBoard();
            _store.Save();
        }
    }
}
