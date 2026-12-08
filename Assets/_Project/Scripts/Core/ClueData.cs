using System;
using System.Collections.Generic;

namespace CaseDoku.Core
{
    // Clue kinds from the sheet tab "Manh mối" (codes C01..C26; C06 is on hold). C17/C18 are used by hints,
    // C19-C21 are the Hard kinds, C22-C26 were added 2026-11-10.
    // C24 "The {Kitchen} had exactly 2 people" is RoomCount with Count > 0 (C12 is Count = 0).
    public enum ClueType
    {
        OnFloor,          // C01 {X} was standing on a {rug}.            Target = ObjectId
        BesideObject,     // C02 {X} was beside a {fan}.                 Target = ObjectId
        WithObject,       // C03 {X} was with a {plant}.                 Target = ObjectId
        WithPerson,       // C04 {X} was with {Y}.                       Target = CharacterId
        Alone,            // C05 {X} was alone.
        InRoom,           // C07 {X} was in the {Kitchen}.               Target = RoomId
        VictimAlone,      // C08 The Victim was alone with someone.
        NotInRoom,        // C09 {X} was not in the {Kitchen}.           Target = RoomId
        NotBesideObject,  // C10 {X} was not beside any {fan}.           Target = ObjectId
        SameLineObject,   // C11 {X} was in the same row as a {bed}.     Target = ObjectId, Axis = Row | Col
        RoomCount,        // C12 Nobody was in the {Kitchen}.            Target = RoomId, Count
        DifferentRooms,   // C13 {X} and {Y} were in different rooms.    Target = CharacterId
        Position,         // C14 {X} was in a corner.                    Target = Corner | OuterWall
        OnSeat,           // C16 {X} was sitting on a {chair}.           Target = ObjectId
        InRow,            // C17 {X} was in row {2}.                     Target = row index from 0 (shown from 1)
        InCol,            // C18 {X} was in column {5}.                  Target = column index from 0 (shown from 1)
        RoomCorner,       // C19 {X} was in a corner of the room.        (corner of their own room, not of the board)
        NotRoomCorner,    // C20 {X} was not in a corner of the room.
        NoObjectBeside,   // C21 {X} was not beside any furniture.       (no object of any kind, rugs included)
        RowOrder,         // C22 {X} was in a row above {Y}.             Target = CharacterId, Axis = Above | Below
        ColOrder,         // C23 {X} was in a column left of {Y}.        Target = CharacterId, Axis = Left | Right
        Outdoors,         // C25 {X} was outdoors.                       Target = Outdoors | Indoors (Catalog.IsOutdoorFloor)
        WithOneOther,     // C26 {X} was with exactly one other person.  (the victim counts as a person)
    }

    [Serializable]
    public class ClueData
    {
        public string ClueId;
        public CluePart[] Parts;        // 2-3 parts = compound clue (C15): "A and B", "A, B and C"
        public LocText TextOverride;    // optional hand-written text

        // Every character the clue mentions: used to highlight clues for a chip and to strike a clue
        // once all of them are on the board.
        public IEnumerable<string> Characters(string victimId)
        {
            var seen = new HashSet<string>();
            foreach (CluePart p in Parts)
            {
                if (p.Kind == ClueType.VictimAlone)
                {
                    if (victimId != null && seen.Add(victimId)) yield return victimId;
                    continue;
                }
                if (!string.IsNullOrEmpty(p.Subject) && seen.Add(p.Subject)) yield return p.Subject;
                if (p.TargetIsCharacter && seen.Add(p.Target)) yield return p.Target;
            }
        }
    }

    [Serializable]
    public class CluePart
    {
        public string Type;     // ClueType name
        public string Subject;  // CharacterId; empty for VictimAlone and RoomCount
        public string Target;   // ObjectId, CharacterId, RoomId or Corner/OuterWall, by Type
        public string Axis;     // SameLineObject "Row" | "Col"; RowOrder "Above" | "Below"; ColOrder "Left" | "Right"
        public int Count;       // RoomCount only
        public int Say;         // which wording of the sentence (R07), 0 = the first; wraps when a language has fewer

        public ClueType Kind => Enum.TryParse(Type, out ClueType t) ? t : throw new FormatException($"Unknown clue type '{Type}'");

        public bool TargetIsCharacter => Kind == ClueType.WithPerson || Kind == ClueType.DifferentRooms
                                         || Kind == ClueType.RowOrder || Kind == ClueType.ColOrder;

        public int TargetRoom => int.Parse(Target);
        public int TargetIndex => int.Parse(Target); // InRow / InCol
    }
}
