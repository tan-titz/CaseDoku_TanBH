using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Exhaustive search used to validate case data: counts the boards that satisfy every rule and clue.
    // The victim's cell is given (the game shows the body from the start), so only the suspects are searched.
    // A valid case has exactly 1. Not the hint solver (that one has to reason step by step, roadmap step 6).
    //
    // Search: first pick one standable cell per row with distinct columns, so room head-counts are known;
    // then hand those cells to the suspects, judging each clue as soon as everyone it names is placed.
    public static class SolutionCounter
    {
        public static int Count(Board b, int limit, out Placement first)
        {
            var s = new Search(b, limit);
            s.Rows(0);
            first = s.Found > 0 ? s.All[0] : null;
            return s.Found;
        }

        // Up to `limit` boards that satisfy every rule and clue (the Level Editor shows how two of them differ).
        public static List<Placement> Find(Board b, int limit)
        {
            var s = new Search(b, limit);
            s.Rows(0);
            return s.All;
        }

        private sealed class Search : IPlacement
        {
            private readonly Board _b;
            private readonly int _limit;
            private readonly int _n;
            private readonly string[] _ids;
            private readonly string _victim;
            private readonly Pos? _victimAt;
            private readonly List<ClueData>[] _cluesAtDepth; // clues fully decided once suspect i is placed
            private readonly Pos[] _cells;                    // chosen cell per row
            private readonly bool[] _colUsed;
            private readonly bool[] _cellUsed;
            private readonly Dictionary<int, int> _roomCount = new Dictionary<int, int>();
            private readonly Dictionary<string, Pos> _at = new Dictionary<string, Pos>();

            public int Found;
            public readonly List<Placement> All = new List<Placement>();

            public Search(Board b, int limit)
            {
                _b = b;
                _limit = limit;
                _n = b.Size;
                CaseData c = b.Case;
                _victim = c.VictimId;
                foreach (PlacementData p in c.Solution ?? new PlacementData[0])
                    if (p.CharacterId == _victim) _victimAt = new Pos(p.Row, p.Col);
                _ids = new string[c.Suspects.Length];
                var order = new Dictionary<string, int>();
                for (int i = 0; i < _ids.Length; i++) { _ids[i] = c.Suspects[i].CharacterId; order[_ids[i]] = i; }

                _cluesAtDepth = new List<ClueData>[_ids.Length];
                for (int i = 0; i < _ids.Length; i++) _cluesAtDepth[i] = new List<ClueData>();
                var roomOnly = new List<ClueData>();
                foreach (ClueData clue in c.Clues)
                {
                    int last = -1;
                    foreach (string id in clue.Characters(_victim))
                        if (order.TryGetValue(id, out int k) && k > last) last = k;
                    if (last < 0) roomOnly.Add(clue); else _cluesAtDepth[last].Add(clue);
                }
                // Clues naming nobody (RoomCount) only need the cell set; judge them before suspect 0.
                _cluesAtDepth[0].InsertRange(0, roomOnly);

                _cells = new Pos[_n];
                _colUsed = new bool[_n];
                _cellUsed = new bool[_n];
            }

            public bool TryGet(string id, out Pos pos) => _at.TryGetValue(id, out pos);
            public int CountInRoom(int roomId) => _roomCount.TryGetValue(roomId, out int n) ? n : 0;

            public void Rows(int r)
            {
                if (Found >= _limit) return;
                if (r == _n) { CountRooms(); Assign(0); return; }
                for (int c = 0; c < _n; c++)
                {
                    var p = new Pos(r, c);
                    if (_colUsed[c] || !_b.CanStand(p)) continue;
                    if (_victimAt.HasValue && _victimAt.Value.Row == r && _victimAt.Value.Col != c) continue;
                    _colUsed[c] = true;
                    _cells[r] = p;
                    Rows(r + 1);
                    _colUsed[c] = false;
                }
            }

            private void CountRooms()
            {
                _roomCount.Clear();
                foreach (Pos p in _cells)
                {
                    int room = _b.RoomOf(p);
                    _roomCount[room] = CountInRoom(room) + 1;
                }
            }

            private void Assign(int i)
            {
                if (Found >= _limit) return;
                if (i == _ids.Length)
                {
                    Found++;
                    var found = new Placement(_b);
                    foreach (KeyValuePair<string, Pos> kv in _at) found.Set(kv.Key, kv.Value);
                    All.Add(found);
                    return;
                }
                for (int k = 0; k < _n; k++)
                {
                    if (_cellUsed[k]) continue;
                    Pos p = _cells[k];
                    if (_ids[i] == _victim && (CountInRoom(_b.RoomOf(p)) != 2 || (_victimAt.HasValue && !p.Equals(_victimAt.Value)))) continue; // L10
                    _cellUsed[k] = true;
                    _at[_ids[i]] = p;
                    if (CluesHold(i)) Assign(i + 1);
                    _at.Remove(_ids[i]);
                    _cellUsed[k] = false;
                }
            }

            private bool CluesHold(int depth)
            {
                foreach (ClueData clue in _cluesAtDepth[depth])
                    if (ClueRules.Holds(clue, _b, this, _victim) == false) return false;
                return true;
            }
        }
    }
}
