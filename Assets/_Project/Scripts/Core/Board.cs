using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    public readonly struct Pos : IEquatable<Pos>
    {
        public readonly int Row;
        public readonly int Col;

        public Pos(int row, int col) { Row = row; Col = col; }

        public bool Equals(Pos o) => Row == o.Row && Col == o.Col;
        public override bool Equals(object obj) => obj is Pos p && Equals(p);
        public override int GetHashCode() => Row * 31 + Col;
        public override string ToString() => $"({Row},{Col})";
    }

    // The fixed layout of a case: rooms, objects, adjacency. Walls are not stored;
    // two neighbouring cells in different rooms have a wall between them (rule L08).
    public sealed class Board
    {
        private static readonly (int dr, int dc)[] Dirs = { (-1, 0), (1, 0), (0, -1), (0, 1) };

        private readonly CellData[,] _cells;
        private readonly Dictionary<int, RoomData> _rooms = new Dictionary<int, RoomData>();

        public CaseData Case { get; }
        public int Size { get; }
        public IReadOnlyCollection<RoomData> Rooms => _rooms.Values;

        public Board(CaseData data)
        {
            Case = data;
            Size = data.GridSize;
            _cells = new CellData[Size, Size];
            foreach (CellData c in data.Cells) _cells[c.Row, c.Col] = c;
            foreach (RoomData r in data.Rooms) _rooms[r.RoomId] = r;
        }

        public bool InBounds(int r, int c) => r >= 0 && c >= 0 && r < Size && c < Size;
        public CellData Cell(Pos p) => _cells[p.Row, p.Col];
        public int RoomOf(Pos p) => _cells[p.Row, p.Col].RoomId;
        public RoomData Room(int roomId) => _rooms[roomId];
        public string ObjectAt(Pos p) => _cells[p.Row, p.Col].ObjectId;
        public CellType TypeAt(Pos p) => Catalog.CellTypeOf(ObjectAt(p));
        public bool CanStand(Pos p) => TypeAt(p) != CellType.Block;

        public bool HasObject(Pos p, string objectId) =>
            !string.IsNullOrEmpty(objectId) && ObjectAt(p) == objectId;

        // Cells "beside" p: up, down, left, right, same room (rules L07, L08).
        public IEnumerable<Pos> Beside(Pos p)
        {
            foreach ((int dr, int dc) in Dirs)
            {
                int r = p.Row + dr, c = p.Col + dc;
                if (InBounds(r, c) && _cells[r, c].RoomId == RoomOf(p)) yield return new Pos(r, c);
            }
        }

        // True when a wall separates p from its neighbour in the given direction (for drawing).
        public bool WallTowards(Pos p, int dr, int dc)
        {
            int r = p.Row + dr, c = p.Col + dc;
            return InBounds(r, c) && _cells[r, c].RoomId != RoomOf(p);
        }

        public IEnumerable<Pos> AllCells()
        {
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    yield return new Pos(r, c);
        }

        public bool RoomHasObject(int roomId, string objectId)
        {
            foreach (Pos p in AllCells())
                if (RoomOf(p) == roomId && HasObject(p, objectId)) return true;
            return false;
        }

        public bool IsCorner(Pos p) => (p.Row == 0 || p.Row == Size - 1) && (p.Col == 0 || p.Col == Size - 1);

        // Corner of p's own room: a wall (or the board edge) both above/below and left/right of it (C19, C20).
        public bool IsRoomCorner(Pos p) =>
            (Bounded(p, -1, 0) || Bounded(p, 1, 0)) && (Bounded(p, 0, -1) || Bounded(p, 0, 1));

        private bool Bounded(Pos p, int dr, int dc) => !InBounds(p.Row + dr, p.Col + dc) || WallTowards(p, dr, dc);
        public bool IsOutdoors(Pos p) => Catalog.IsOutdoorFloor(Room(RoomOf(p)).Floor);

        // Rooms of both kinds: only then does "was outdoors / indoors" (C25) tell the player anything.
        public bool HasIndoorsAndOutdoors
        {
            get
            {
                bool indoor = false, outdoor = false;
                foreach (RoomData r in Rooms)
                    if (Catalog.IsOutdoorFloor(r.Floor)) outdoor = true; else indoor = true;
                return indoor && outdoor;
            }
        }
        public bool IsOuter(Pos p) => p.Row == 0 || p.Col == 0 || p.Row == Size - 1 || p.Col == Size - 1;
    }
}
