using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    public enum TargetKind { None, Object, Seat, Rug, Person, Room, Row, Col }

    // One entry of the Level Editor's clue menu (LE03): a clue type, plus the Axis or fixed Target that makes it one
    // phrase ("was in a row above" = RowOrder + Above), and what the third chip picks.
    public sealed class ClueKind
    {
        public readonly string Group;
        public readonly string Label;
        public readonly ClueType Type;
        public readonly string Axis;        // fixed Axis, or ""
        public readonly string FixedTarget; // fixed Target (Corner, OuterWall, Outdoors, Indoors), or null
        public readonly TargetKind Target;

        public ClueKind(string group, string label, ClueType type, TargetKind target, string axis = "", string fixedTarget = null)
        {
            Group = group;
            Label = label;
            Type = type;
            Target = target;
            Axis = axis;
            FixedTarget = fixedTarget;
        }

        public bool HasSubject => Type != ClueType.VictimAlone && Type != ClueType.RoomCount;
        public bool HintOk => HintPlanner.Kinds.Contains(Type);

        public bool Matches(CluePart p) =>
            p.Type == Type.ToString() && (Axis == "" || p.Axis == Axis) && (FixedTarget == null || p.Target == FixedTarget);
    }

    public static class ClueVocab
    {
        public static readonly IReadOnlyList<ClueKind> Kinds = new[]
        {
            new ClueKind("Place", "was in room", ClueType.InRoom, TargetKind.Room),
            new ClueKind("Place", "was not in room", ClueType.NotInRoom, TargetKind.Room),
            new ClueKind("Place", "was in row", ClueType.InRow, TargetKind.Row),
            new ClueKind("Place", "was in column", ClueType.InCol, TargetKind.Col),
            new ClueKind("Place", "in a corner of the room", ClueType.RoomCorner, TargetKind.None),
            new ClueKind("Place", "not in a corner of the room", ClueType.NotRoomCorner, TargetKind.None),
            new ClueKind("Place", "in a corner of the board", ClueType.Position, TargetKind.None, "", "Corner"),
            new ClueKind("Place", "beside an outer wall", ClueType.Position, TargetKind.None, "", "OuterWall"),
            new ClueKind("Place", "was outdoors", ClueType.Outdoors, TargetKind.None, "", "Outdoors"),
            new ClueKind("Place", "was indoors", ClueType.Outdoors, TargetKind.None, "", "Indoors"),
            new ClueKind("Furniture", "sat on", ClueType.OnSeat, TargetKind.Seat),
            new ClueKind("Furniture", "stood on", ClueType.OnFloor, TargetKind.Rug),
            new ClueKind("Furniture", "was beside", ClueType.BesideObject, TargetKind.Object),
            new ClueKind("Furniture", "was not beside", ClueType.NotBesideObject, TargetKind.Object),
            new ClueKind("Furniture", "not beside any furniture", ClueType.NoObjectBeside, TargetKind.None),
            new ClueKind("Furniture", "was in a room with", ClueType.WithObject, TargetKind.Object),
            new ClueKind("Furniture", "same row as", ClueType.SameLineObject, TargetKind.Object, "Row"),
            new ClueKind("Furniture", "same column as", ClueType.SameLineObject, TargetKind.Object, "Col"),
            new ClueKind("People", "was with", ClueType.WithPerson, TargetKind.Person),
            new ClueKind("People", "was alone", ClueType.Alone, TargetKind.None),
            new ClueKind("People", "was with one other", ClueType.WithOneOther, TargetKind.None),
            new ClueKind("People", "in a different room from", ClueType.DifferentRooms, TargetKind.Person),
            new ClueKind("People", "in a row above", ClueType.RowOrder, TargetKind.Person, "Above"),
            new ClueKind("People", "in a row below", ClueType.RowOrder, TargetKind.Person, "Below"),
            new ClueKind("People", "in a column left of", ClueType.ColOrder, TargetKind.Person, "Left"),
            new ClueKind("People", "in a column right of", ClueType.ColOrder, TargetKind.Person, "Right"),
            new ClueKind("Room", "was alone with someone", ClueType.VictimAlone, TargetKind.None),
            new ClueKind("Room", "head count of", ClueType.RoomCount, TargetKind.Room),
        };

        public static ClueKind Of(CluePart p) => Kinds.FirstOrDefault(k => k.Matches(p)) ?? Kinds[0];

        // The words on the third chip.
        public static string TargetName(CluePart p, CaseData c)
        {
            ClueKind k = Of(p);
            switch (k.Target)
            {
                case TargetKind.Object: case TargetKind.Seat: case TargetKind.Rug:
                    return Catalog.ObjectName(p.Target, Lang.En);
                case TargetKind.Person: return Catalog.CharacterName(p.Target, Lang.En);
                case TargetKind.Room:
                    RoomData r = c.Rooms.FirstOrDefault(x => x.RoomId.ToString() == p.Target);
                    return r != null ? r.Name.en : "room?";
                case TargetKind.Row: return "row " + (int.TryParse(p.Target, out int row) ? row + 1 : 0);
                case TargetKind.Col: return "column " + (int.TryParse(p.Target, out int col) ? col + 1 : 0);
                default: return null;
            }
        }

        // A new part of this kind for this subject, with a target taken from the case so it reads at once.
        public static CluePart Make(ClueKind k, string subject, CaseData c, CluePart old = null)
        {
            var p = new CluePart
            {
                Type = k.Type.ToString(), Subject = k.HasSubject ? subject ?? "" : "", Axis = k.Axis,
                Target = k.FixedTarget ?? "", Count = 0, Say = old?.Say ?? 0,
            };
            if (k.FixedTarget == null)
            {
                List<string> options = Targets(k.Target, c, p.Subject);
                string keep = old != null && Of(old).Target == k.Target ? old.Target : null;
                p.Target = keep != null && options.Contains(keep) ? keep : options.FirstOrDefault() ?? "";
            }
            return p;
        }

        // Values the third chip can take for this case.
        public static List<string> Targets(TargetKind t, CaseData c, string subject)
        {
            IEnumerable<string> objects = c.Cells.Select(x => x.ObjectId).Where(o => !string.IsNullOrEmpty(o)).Distinct().OrderBy(o => o);
            switch (t)
            {
                case TargetKind.Object: return objects.ToList();
                case TargetKind.Seat: return objects.Where(o => Catalog.CellTypeOf(o) == CellType.Seat).ToList();
                case TargetKind.Rug: return objects.Where(o => Catalog.CellTypeOf(o) == CellType.Floor).ToList();
                case TargetKind.Person: return c.Suspects.Select(s => s.CharacterId).Where(id => id != subject).ToList();
                case TargetKind.Room: return c.Rooms.Select(r => r.RoomId.ToString()).ToList();
                case TargetKind.Row: case TargetKind.Col: return Enumerable.Range(0, c.GridSize).Select(i => i.ToString()).ToList();
                default: return new List<string>();
            }
        }
    }
}
