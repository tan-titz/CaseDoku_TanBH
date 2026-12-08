using System.Text;

namespace CaseDoku.Core
{
    // Builds clue sentences from templates (sheet "Manh mối"). With rich = true, names are bold and
    // object names italic (R01), as TextMeshPro tags.
    public static class ClueText
    {
        public static string Build(ClueData clue, Board b, Lang lang, bool rich = true)
        {
            if (clue.TextOverride != null && !string.IsNullOrEmpty(clue.TextOverride.Get(lang)))
                return clue.TextOverride.Get(lang);

            var sb = new StringBuilder();
            string lastSubject = null;
            for (int i = 0; i < clue.Parts.Length; i++)
            {
                CluePart p = clue.Parts[i];
                if (i > 0) sb.Append(i < clue.Parts.Length - 1 ? ", " : lang == Lang.Vi ? " và " : " and ");

                // "X was beside a fan and alone." / "X was not beside a fan, was alone and ..." - later parts drop a repeated subject (C15).
                // "A and B were in different rooms" reads well alone; inside a compound clue it becomes a predicate.
                bool hasSubject = Predicate(p, b, lang, rich) != null && !(p.Kind == ClueType.DifferentRooms && clue.Parts.Length == 1);
                if (hasSubject)
                {
                    if (p.Subject != lastSubject) sb.Append(Person(p.Subject, lang, rich)).Append(' ');
                    sb.Append(Predicate(p, b, lang, rich));
                    lastSubject = p.Subject;
                }
                else
                {
                    sb.Append(Sentence(p, b, lang, rich));
                    lastSubject = null;
                }
            }
            if (sb.Length > 0) sb[0] = char.ToUpper(sb[0]);
            sb.Append('.');
            return sb.ToString();
        }

        // Verb phrase after the subject, or null for sentences without a leading subject.
        // Most kinds have 2-3 wordings with the same meaning (R07), picked by CluePart.Say; never he/she.
        private static string Predicate(CluePart p, Board b, Lang lang, bool rich)
        {
            bool vi = lang == Lang.Vi;
            string obj = string.IsNullOrEmpty(p.Target) ? null : Obj(p.Target, lang, rich);
            string a = string.IsNullOrEmpty(p.Target) ? "" : A(p.Target);
            string who = p.TargetIsCharacter ? Mention(p.Target, lang, rich) : null;
            switch (p.Kind)
            {
                case ClueType.OnFloor:
                    return vi ? Say(p, $"đứng trên {obj}", $"đứng ngay trên {obj}")
                              : Say(p, $"was standing on {a} {obj}", $"stood on {a} {obj}");
                case ClueType.OnSeat:
                    return vi ? Say(p, $"ngồi trên {obj}", $"đang ngồi trên {obj}")
                              : Say(p, $"was sitting on {a} {obj}", $"sat on {a} {obj}", $"was seated on {a} {obj}");
                case ClueType.BesideObject:
                    return vi ? Say(p, $"đứng cạnh {obj}", $"ở ngay cạnh {obj}", $"ở sát bên {obj}")
                              : Say(p, $"was beside {a} {obj}", $"was next to {a} {obj}", $"was right beside {a} {obj}");
                case ClueType.NotBesideObject:
                    return vi ? Say(p, $"không đứng cạnh {obj} nào", $"không ở cạnh {obj} nào")
                              : Say(p, $"was not beside any {obj}", $"was not next to any {obj}");
                case ClueType.WithObject:
                    return vi ? Say(p, $"ở cùng phòng với {obj}", $"ở phòng có {obj}")
                              : Say(p, $"was in a room with {a} {obj}", $"was in the same room as {a} {obj}", $"shared a room with {a} {obj}");
                case ClueType.WithPerson:
                    return vi ? Say(p, $"ở cùng phòng với {who}", $"ở chung phòng với {who}")
                              : Say(p, $"was with {who}", $"was in the same room as {who}", $"shared a room with {who}");
                case ClueType.DifferentRooms:
                    return vi ? Say(p, $"không ở cùng phòng với {who}", $"ở khác phòng với {who}")
                              : Say(p, $"was not in the same room as {who}", $"was in a different room from {who}");
                case ClueType.Alone:
                    return vi ? Say(p, "ở một mình", "là người duy nhất trong phòng")
                              : Say(p, "was alone", "was the only person in the room");
                case ClueType.WithOneOther:
                    return vi ? Say(p, "ở cùng đúng một người khác", "ở chung phòng với đúng một người", "ở trong phòng có đúng hai người")
                              : Say(p, "was with exactly one other person", "shared a room with just one other person", "was in a room with exactly two people");
                case ClueType.InRoom:
                    return vi ? Say(p, $"ở trong {Room(p, b, lang, rich)}", $"ở {Room(p, b, lang, rich)}")
                              : Say(p, $"was in the {Room(p, b, lang, rich)}", $"was somewhere in the {Room(p, b, lang, rich)}");
                case ClueType.NotInRoom:
                    return vi ? Say(p, $"không ở {Room(p, b, lang, rich)}", $"không ở trong {Room(p, b, lang, rich)}")
                              : Say(p, $"was not in the {Room(p, b, lang, rich)}", $"stayed out of the {Room(p, b, lang, rich)}");
                case ClueType.SameLineObject:
                {
                    bool row = p.Axis != "Col";
                    string line = vi ? (row ? "hàng" : "cột") : (row ? "row" : "column");
                    return vi ? Say(p, $"ở cùng {line} với {obj}", $"ở chung {line} với {obj}")
                              : Say(p, $"was in the same {line} as {a} {obj}", $"shared a {line} with {a} {obj}");
                }
                case ClueType.Position:
                    // The board's edge, never a wall between two rooms (that reading leaves some Hard boards with two answers).
                    // One wording only, so the meaning stays exact.
                    return p.Target == "Corner" ? (vi ? "ở góc bàn" : "was in a corner of the board")
                                                : (vi ? "đứng sát tường ngoài" : "was beside an outer wall");
                case ClueType.InRow: return vi ? $"ở hàng {p.TargetIndex + 1}" : $"was in row {p.TargetIndex + 1}";
                case ClueType.InCol: return vi ? $"ở cột {p.TargetIndex + 1}" : $"was in column {p.TargetIndex + 1}";
                case ClueType.RoomCorner:
                    return vi ? Say(p, "ở góc phòng", "ở một góc của phòng")
                              : Say(p, "was in a corner of the room", "was tucked in a corner of the room");
                case ClueType.NotRoomCorner:
                    return vi ? Say(p, "không ở góc phòng", "không ở góc nào của phòng")
                              : Say(p, "was not in a corner of the room", "was not in any corner of the room");
                case ClueType.NoObjectBeside:
                    return vi ? Say(p, "không đứng cạnh đồ vật nào", "không ở cạnh món đồ nào")
                              : Say(p, "was not beside any furniture", "was not next to any furniture");
                case ClueType.RowOrder:
                    if (p.Axis == "Below")
                        return vi ? Say(p, $"ở hàng phía dưới {who}", $"ở thấp hơn {who}", $"ở đâu đó phía dưới {who}")
                                  : Say(p, $"was in a row below {who}", $"was lower down than {who}", $"was somewhere below {who}");
                    return vi ? Say(p, $"ở hàng phía trên {who}", $"ở cao hơn {who}", $"ở đâu đó phía trên {who}")
                              : Say(p, $"was in a row above {who}", $"was higher up than {who}", $"was somewhere above {who}");
                case ClueType.ColOrder:
                {
                    bool left = p.Axis != "Right";
                    string side = vi ? (left ? "trái" : "phải") : (left ? "left" : "right");
                    return vi ? Say(p, $"ở cột bên {side} {who}", $"ở bên {side} {who}", $"ở đâu đó bên {side} {who}")
                              : Say(p, $"was in a column {side} of {who}", $"was to the {side} of {who}", $"was somewhere {side} of {who}");
                }
                case ClueType.Outdoors:
                    if (p.Target == "Indoors")
                        return vi ? Say(p, "ở trong nhà", "ở bên trong") : Say(p, "was indoors", "was inside");
                    return vi ? Say(p, "ở ngoài trời", "ở bên ngoài") : Say(p, "was outdoors", "was outside", "was out in the open air");
            }
            return null;
        }

        private static string Sentence(CluePart p, Board b, Lang lang, bool rich)
        {
            bool vi = lang == Lang.Vi;
            switch (p.Kind)
            {
                case ClueType.VictimAlone:
                {
                    // The case's own victim by name ("Basil"), or "the Victim" in cases that still use the shared one.
                    string v = Mention(b.Case?.VictimId ?? "victim", lang, rich);
                    return vi ? Say(p, $"{v} ở riêng với một người", $"{v} ở cùng đúng một người",
                                       $"chỉ có đúng một người ở cùng phòng với {v}", $"{v} không ở một mình: trong phòng còn đúng một người nữa")
                              : Say(p, $"{v} was alone with someone", $"{v} was with just one other person",
                                       $"exactly one other person was in the room with {v}", $"{v} was not alone: one other person was there");
                }
                case ClueType.DifferentRooms:
                {
                    string x = Person(p.Subject, lang, rich), y = Mention(p.Target, lang, rich);
                    return vi ? Say(p, $"{x} và {y} ở hai phòng khác nhau", $"{x} và {y} không ở cùng phòng")
                              : Say(p, $"{x} and {y} were in different rooms", $"{x} and {y} were not in the same room");
                }
                case ClueType.RoomCount:
                {
                    string room = Room(p, b, lang, rich);
                    if (p.Count == 0)
                        return vi ? Say(p, $"không ai ở {room}", $"{room} không có ai")
                                  : Say(p, $"nobody was in the {room}", $"the {room} was empty");
                    // C24: exactly N people, the victim included.
                    string people = p.Count == 1 ? "person" : "people", were = p.Count == 1 ? "was" : "were";
                    return vi ? Say(p, $"{room} có {p.Count} người", $"có đúng {p.Count} người ở {room}")
                              : Say(p, $"the {room} had {p.Count} {people}", $"there {were} exactly {p.Count} {people} in the {room}",
                                       $"exactly {p.Count} {people} {were} in the {room}");
                }
            }
            return "";
        }

        // The most wordings any kind has: the generator picks CluePart.Say below this.
        public const int MaxWordings = 4;

        // Wording number p.Say, wrapping round when this kind or language has fewer.
        private static string Say(CluePart p, params string[] ways)
        {
            int i = p.Say % ways.Length;
            return ways[i < 0 ? i + ways.Length : i];
        }

        // A person named after the verb: "above the Victim", not "above Victim" (named victims need no article).
        private static string Mention(string id, Lang lang, bool rich) =>
            id == "victim" && lang == Lang.En ? "the " + Person(id, lang, rich) : Person(id, lang, rich);

        private static string Person(string id, Lang lang, bool rich)
        {
            string name = Catalog.CharacterName(id, lang);
            return rich ? $"<b>{name}</b>" : name;
        }

        private static string Obj(string id, Lang lang, bool rich)
        {
            string name = Catalog.ObjectName(id, lang);
            return rich ? $"<i>{name}</i>" : name;
        }

        private static string Room(CluePart p, Board b, Lang lang, bool rich)
        {
            string name = b.Room(p.TargetRoom).Name.Get(lang);
            return rich ? $"<b>{name}</b>" : name;
        }

        private static string A(string objectId)
        {
            string n = Catalog.ObjectName(objectId, Lang.En);
            return n.Length > 0 && "aeiou".IndexOf(char.ToLower(n[0])) >= 0 ? "an" : "a";
        }
    }
}
