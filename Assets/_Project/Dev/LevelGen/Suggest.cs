using System;
using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    // What the Level Editor's Suggest button asks of the generator: every true fact about one person on a drawn board,
    // and a whole clue set for a board whose rooms, objects and people were placed by hand.
    public static partial class Generator
    {
        // Every one-part fact true for `s` where the board puts them, the basic kinds first. Facts about the
        // victim's own head count are left out (the victim clue says that).
        public static List<CluePart> Facts(Board b, Placement at, string s)
        {
            var list = new List<CluePart>();
            if (!at.TryGet(s, out Pos x)) return list;
            int room = b.RoomOf(x);
            string here = b.ObjectAt(x);
            var beside = b.Beside(x).Select(b.ObjectAt).Where(o => o != "").Distinct().OrderBy(o => o).ToList();
            var kinds = b.AllCells().Select(b.ObjectAt).Where(o => o != "").Distinct().OrderBy(o => o).ToList();

            if (here != "") list.Add(Part(Catalog.CellTypeOf(here) == CellType.Seat ? ClueType.OnSeat : ClueType.OnFloor, s, here));
            foreach (string o in beside) list.Add(Part(ClueType.BesideObject, s, o));
            list.Add(Part(ClueType.InRoom, s, room.ToString()));
            int people = at.CountInRoom(room);
            if (people == 1) list.Add(Part(ClueType.Alone, s));
            if (people == 2) list.Add(Part(ClueType.WithOneOther, s));
            foreach (KeyValuePair<string, Pos> kv in at.All.OrderBy(kv => kv.Key))
                if (kv.Key != s && kv.Key != b.Case.VictimId && b.RoomOf(kv.Value) == room) list.Add(Part(ClueType.WithPerson, s, kv.Key));

            foreach (string o in RoomObjects(b, room).Where(o => o != here && !beside.Contains(o)).OrderBy(o => o))
                list.Add(Part(ClueType.WithObject, s, o));
            foreach (string o in LineObjects(b, x, true).OrderBy(o => o)) list.Add(Part(ClueType.SameLineObject, s, o, "Row"));
            foreach (string o in LineObjects(b, x, false).OrderBy(o => o)) list.Add(Part(ClueType.SameLineObject, s, o, "Col"));
            if (beside.Count == 0) list.Add(Part(ClueType.NoObjectBeside, s));
            else foreach (string o in kinds.Where(o => !beside.Contains(o))) list.Add(Part(ClueType.NotBesideObject, s, o));
            list.Add(Part(b.IsRoomCorner(x) ? ClueType.RoomCorner : ClueType.NotRoomCorner, s));
            if (b.IsCorner(x)) list.Add(Part(ClueType.Position, s, "Corner"));
            if (b.IsOuter(x)) list.Add(Part(ClueType.Position, s, "OuterWall"));
            if (b.HasIndoorsAndOutdoors) list.Add(Part(ClueType.Outdoors, s, b.IsOutdoors(x) ? "Outdoors" : "Indoors"));
            foreach (RoomData r in b.Rooms.Where(r => r.RoomId != room)) list.Add(Part(ClueType.NotInRoom, s, r.RoomId.ToString()));
            list.Add(Part(ClueType.InRow, s, x.Row.ToString()));
            list.Add(Part(ClueType.InCol, s, x.Col.ToString()));
            foreach (KeyValuePair<string, Pos> kv in at.All.Where(kv => kv.Key != s).OrderBy(kv => kv.Key))
            {
                if (kv.Key != b.Case.VictimId && b.RoomOf(kv.Value) != room) list.Add(Part(ClueType.DifferentRooms, s, kv.Key));
                list.Add(Part(ClueType.RowOrder, s, kv.Key, x.Row < kv.Value.Row ? "Above" : "Below"));
                list.Add(Part(ClueType.ColOrder, s, kv.Key, x.Col < kv.Value.Col ? "Left" : "Right"));
            }
            return list;
        }

        // A clue set (with hints) for the drawn board, as the generator would write it for that placement, or null when
        // none of its tries gives one solution inside the difficulty's window. The case's teaser is kept.
        public static GenResult WriteClues(CaseData drawn, Random rng)
        {
            GenSpec spec = GenSpec.For(drawn.Level);
            var c = new CaseData
            {
                CaseId = drawn.CaseId, StoryId = drawn.StoryId, Difficulty = drawn.Difficulty, CaseNumber = drawn.CaseNumber,
                GridSize = drawn.GridSize, Teaser = drawn.Teaser, Rooms = drawn.Rooms, Cells = drawn.Cells, Suspects = drawn.Suspects,
                Clues = new ClueData[0],
            };
            var board = new Board(c);
            string[] suspects = c.Suspects.Where(s => !s.IsVictim).Select(s => s.CharacterId).ToArray();
            // Victim first, as Place writes it.
            PlacementData[] solution = drawn.Solution.OrderBy(p => p.CharacterId == c.VictimId ? 0 : 1).ToArray();
            var counts = board.AllCells().Select(board.ObjectAt).Where(o => o != "").GroupBy(o => o).ToDictionary(g => g.Key, g => g.Count());
            string[] types = counts.Keys.ToArray();

            GenResult best = null;
            for (int i = 0; i < (spec.Compound ? 8 : 4); i++)
                best = spec.Compound ? CompoundFor(spec, c, board, suspects, types, solution, rng, best)
                                     : CluesFor(spec, c, board, suspects, counts, solution, rng, best);
            if (best == null) return null;
            CaseData result = best.Case;
            result.CaseId = drawn.CaseId;
            result.StoryId = drawn.StoryId;
            result.CaseNumber = drawn.CaseNumber;
            result.Teaser = drawn.Teaser;
            result.Solution = drawn.Solution;
            Finish(result, rng, teaser: false);
            return best;
        }
    }
}
