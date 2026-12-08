using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Who stands where. Used both for a finished board (Submit) and a partial one (solver search):
    // a clue part is only judged once every character it names has a position.
    public interface IPlacement
    {
        bool TryGet(string characterId, out Pos pos);
        int CountInRoom(int roomId);   // people currently placed in the room
    }

    public sealed class Placement : IPlacement
    {
        private readonly Board _board;
        private readonly Dictionary<string, Pos> _at = new Dictionary<string, Pos>();

        public Placement(Board board) { _board = board; }

        public Placement(Board board, IEnumerable<PlacementData> list) : this(board)
        {
            foreach (PlacementData p in list) _at[p.CharacterId] = new Pos(p.Row, p.Col);
        }

        public IReadOnlyDictionary<string, Pos> All => _at;
        public int Count => _at.Count;

        public void Set(string id, Pos p) => _at[id] = p;
        public void Remove(string id) => _at.Remove(id);
        public bool TryGet(string id, out Pos pos) => _at.TryGetValue(id, out pos);

        public int CountInRoom(int roomId)
        {
            int n = 0;
            foreach (Pos p in _at.Values)
                if (_board.RoomOf(p) == roomId) n++;
            return n;
        }

        public string WhoIsAt(Pos pos)
        {
            foreach (KeyValuePair<string, Pos> kv in _at)
                if (kv.Value.Equals(pos)) return kv.Key;
            return null;
        }
    }

    public static class ClueRules
    {
        // null = cannot be judged yet (a named character has no position).
        public static bool? Holds(CluePart part, Board b, IPlacement at, string victimId)
        {
            ClueType kind = part.Kind;

            if (kind == ClueType.RoomCount)
                return at.CountInRoom(part.TargetRoom) == part.Count;

            if (kind == ClueType.VictimAlone)
            {
                if (!at.TryGet(victimId, out Pos v)) return null;
                return at.CountInRoom(b.RoomOf(v)) == 2;
            }

            if (!at.TryGet(part.Subject, out Pos x)) return null;
            int room = b.RoomOf(x);

            switch (kind)
            {
                case ClueType.OnFloor:
                case ClueType.OnSeat:
                    return b.HasObject(x, part.Target);

                case ClueType.BesideObject:
                case ClueType.NotBesideObject:
                {
                    bool beside = false;
                    foreach (Pos n in b.Beside(x))
                        if (b.HasObject(n, part.Target)) { beside = true; break; }
                    return kind == ClueType.BesideObject ? beside : !beside;
                }

                case ClueType.WithObject:
                    return b.RoomHasObject(room, part.Target);

                case ClueType.WithPerson:
                case ClueType.DifferentRooms:
                {
                    if (!at.TryGet(part.Target, out Pos y)) return null;
                    bool same = b.RoomOf(y) == room;
                    return kind == ClueType.WithPerson ? same : !same;
                }

                case ClueType.RowOrder:
                case ClueType.ColOrder:
                {
                    if (!at.TryGet(part.Target, out Pos y)) return null;
                    return Order(part, x, y);
                }

                case ClueType.Alone:
                    return at.CountInRoom(room) == 1;

                case ClueType.WithOneOther:
                    return at.CountInRoom(room) == 2;

                case ClueType.Outdoors:
                    return b.IsOutdoors(x) == (part.Target != "Indoors");

                case ClueType.InRoom:
                    return room == part.TargetRoom;

                case ClueType.NotInRoom:
                    return room != part.TargetRoom;

                case ClueType.SameLineObject:
                {
                    bool byRow = part.Axis != "Col";
                    for (int i = 0; i < b.Size; i++)
                        if (b.HasObject(byRow ? new Pos(x.Row, i) : new Pos(i, x.Col), part.Target)) return true;
                    return false;
                }

                case ClueType.Position:
                    return part.Target == "Corner" ? b.IsCorner(x) : b.IsOuter(x);

                case ClueType.InRow:
                    return x.Row == part.TargetIndex;

                case ClueType.InCol:
                    return x.Col == part.TargetIndex;

                case ClueType.RoomCorner:
                case ClueType.NotRoomCorner:
                    return b.IsRoomCorner(x) == (kind == ClueType.RoomCorner);

                case ClueType.NoObjectBeside:
                    foreach (Pos n in b.Beside(x))
                        if (!string.IsNullOrEmpty(b.ObjectAt(n))) return false;
                    return true;
            }
            return false;
        }

        // C22 / C23 between the subject at x and the target at y. Two people never share a row or a column,
        // so "above" can only mean a smaller row index and "left" a smaller column index.
        public static bool Order(CluePart part, Pos x, Pos y)
        {
            bool row = part.Kind == ClueType.RowOrder;
            switch (part.Axis)
            {
                case "Above" when row: return x.Row < y.Row;
                case "Below" when row: return x.Row > y.Row;
                case "Left" when !row: return x.Col < y.Col;
                case "Right" when !row: return x.Col > y.Col;
            }
            throw new System.FormatException($"Clue {part.Type} has Axis '{part.Axis}' (RowOrder: Above | Below, ColOrder: Left | Right)");
        }

        // Compound clues hold when every part holds (C15).
        public static bool? Holds(ClueData clue, Board b, IPlacement at, string victimId)
        {
            bool? result = true;
            foreach (CluePart part in clue.Parts)
            {
                bool? h = Holds(part, b, at, victimId);
                if (h == false) return false;
                if (h == null) result = null;
            }
            return result;
        }
    }
}
