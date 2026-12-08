using System;
using System.Collections.Generic;
using CaseDoku.Core;

namespace CaseDoku.LevelGen
{
    // Room kinds a generated case can use: floor key (Art_Style §5), name EN/VI (at most 11 characters,
    // CaseValidator.MaxRoomNameLength) and the objects that fit the room. Only objects with a sprite in Art/Items.
    public sealed class RoomKind
    {
        public readonly string Floor;
        public readonly LocText Name;
        public readonly string[] Objects;
        public readonly bool Outdoor;

        public RoomKind(string floor, string en, string vi, bool outdoor, params string[] objects)
        {
            Floor = floor;
            Name = new LocText(en, vi);
            Outdoor = outdoor;
            Objects = objects;
        }
    }

    public static class Themes
    {
        // A house next door: indoor rooms plus at most one garden, jetty or courtyard per case. The first object of each
        // room is its signature (a bedroom always gets its bed); the rest are picked at random, so the same room kind
        // looks different from case to case.
        public static readonly RoomKind[] Rooms =
        {
            new RoomKind("H", "Hall",        "Sảnh",        false, "clock", "doormat", "plant", "lamp", "armchair", "table", "coatrack", "mirror", "fireplace", "balloons", "petbed"),
            new RoomKind("K", "Kitchen",     "Bếp",         false, "stove", "fridge", "table", "stool", "plant", "cake", "hutch", "sink"),
            new RoomKind("O", "Office",      "Văn phòng",   false, "computer", "chair", "lamp", "bookshelf", "plant", "safe", "globe"),
            new RoomKind("P", "Parlor",      "Phòng khách", false, "piano", "sofa", "armchair", "rug", "lamp", "tv", "fireplace", "gramophone", "balloons", "gifts", "birdcage", "petbed"),
            new RoomKind("B", "Bedroom",     "Phòng ngủ",   false, "bed", "wardrobe", "rug", "lamp", "armchair", "mirror", "chaise"),
            new RoomKind("L", "Library",     "Thư viện",    false, "bookshelf", "armchair", "lamp", "rug", "table", "clock", "fireplace", "globe", "chaise"),
            new RoomKind("S", "Study",       "Thư phòng",   false, "computer", "bookshelf", "chair", "lamp", "rug", "globe", "safe"),
            new RoomKind("W", "Bathroom",    "Phòng tắm",   false, "bathtub", "plant", "rug", "stool", "fan", "sink"),
            new RoomKind("G", "Gallery",     "Phòng tranh", false, "statue", "bench", "plant", "rug", "lamp", "easel", "chaise"),
            new RoomKind("U", "Lounge",      "Phòng nghỉ",  false, "tv", "sofa", "rug", "armchair", "piano", "plant", "pooltable", "aquarium", "gramophone", "balloons", "gifts"),
            new RoomKind("V", "Sunroom",     "Phòng kính",  false, "flowers", "plant", "armchair", "table", "fan", "birdcage", "easel", "hammock"),
            new RoomKind("D", "Dining Room", "Phòng ăn",    false, "table", "chair", "clock", "plant", "rug", "hutch", "cake", "buffet", "winerack"),
            new RoomKind("R", "Garage",      "Nhà xe",      false, "crate", "barrel", "stool", "fridge", "lamp", "workbench", "mower", "bicycle"),
            new RoomKind("C", "Cellar",      "Hầm rượu",    false, "barrel", "crate", "stool", "rug", "winerack"),
            new RoomKind("E", "Garden",      "Vườn",        true,  "tree", "bush", "bench", "well", "fountain", "flowers", "lamppost", "swing", "gnome", "mower", "birdbath", "mailbox", "doghouse", "hammock", "deckchair", "kiddiepool"),
            new RoomKind("J", "Jetty",       "Cầu tàu",     true,  "boat", "bench", "rock", "crate", "barrel", "lamppost", "deckchair"),
            new RoomKind("I", "Nursery",     "Phòng trẻ",   false, "toychest", "rocker", "beanbag", "rug", "lamp", "rockinghorse", "playmat", "gifts"),
            new RoomKind("Q", "Laundry",     "Phòng giặt",  false, "washer", "bathmat", "dresser", "stool", "plant", "sink", "petbed"),
            new RoomKind("1", "Home Gym",    "Phòng tập",   false, "treadmill", "yogamat", "pouf", "fan", "plant", "playmat"),
            new RoomKind("2", "Music Room",  "Phòng nhạc",  false, "drums", "guitar", "pouf", "piano", "rug", "gramophone"),
            new RoomKind("3", "Attic",       "Gác mái",     false, "dresser", "rocker", "toychest", "crate", "lamp", "rockinghorse", "easel", "mirror"),
            new RoomKind("4", "Pool",        "Hồ bơi",      true,  "lounger", "picnic", "grill", "lamppost", "flowers", "flamingo", "deckchair", "hammock", "kiddiepool", "buffet"),
            new RoomKind("Y", "Courtyard",   "Sân trong",   true,  "fountain", "bench", "lamppost", "flowers", "plant", "birdbath", "buffet"),
        };

        // Big pieces a room holds at most one of (two pianos in a parlor look wrong; chairs and rugs may repeat).
        public static readonly HashSet<string> OnePerRoom = new HashSet<string>
        {
            "clock", "stove", "fridge", "piano", "sofa", "tv", "bed", "wardrobe", "bathtub", "well", "fountain",
            "washer", "treadmill", "drums", "pooltable", "grill", "aquarium", "workbench",
            "cake", "buffet", "fireplace", "safe", "hutch", "winerack", "doghouse", "mailbox", "kiddiepool", "gramophone",
        };

        // Teasers in the tone of the Next Door plot (Maple Lane, house parties, cake). Each room kind has lines about its
        // signature object, which every room of that kind holds, so a line never names something that is not there.
        private static readonly Dictionary<string, (string en, string vi)[]> RoomTeasers = new Dictionary<string, (string, string)[]>
        {
            ["H"] = new[] {
                ("The hall clock struck nine. Not every guest heard it.", "Đồng hồ ở sảnh điểm chín giờ. Không phải vị khách nào cũng còn nghe thấy."),
                ("Coats on the hooks, boots by the door, and a body in the hall.", "Áo trên móc, giày bên cửa, và một cái xác giữa sảnh.") },
            ["K"] = new[] {
                ("Something was left on the stove a little too long.", "Có thứ gì đó bị để trên bếp lò hơi quá lâu."),
                ("Too many cooks in the kitchen. Now there is one fewer.", "Bếp quá đông người. Giờ thì bớt đi một.") },
            ["O"] = new[] {
                ("The office computer was still on. Its owner was not.", "Máy tính trong văn phòng vẫn bật. Chủ của nó thì không còn."),
                ("Working late at the office never looked this bad.", "Ở lại văn phòng làm muộn chưa bao giờ tệ đến thế.") },
            ["P"] = new[] {
                ("The piano in the parlor stopped halfway through the song.", "Đàn piano ở phòng khách im bặt giữa bài."),
                ("Tea in the parlor, a slice of cake, then a scream.", "Trà ở phòng khách, một miếng bánh, rồi một tiếng hét.") },
            ["B"] = new[] {
                ("Someone went to bed early and never woke up.", "Có người đi ngủ sớm và không bao giờ dậy nữa."),
                ("The guest bedroom was made up for one night only.", "Phòng ngủ cho khách chỉ dọn sẵn đúng một đêm.") },
            ["L"] = new[] {
                ("A book fell off the library shelf. So did its reader.", "Một cuốn sách rơi khỏi kệ trong thư viện. Người đọc nó cũng vậy."),
                ("Quiet, please. The library has never been this quiet.", "Xin giữ im lặng. Thư viện chưa bao giờ im lặng đến thế.") },
            ["S"] = new[] {
                ("Someone was writing a very angry letter in the study.", "Có người đang viết một lá thư rất giận dữ trong thư phòng."),
                ("The study door was locked from the inside. Or was it?", "Cửa thư phòng khóa từ bên trong. Thật vậy sao?") },
            ["W"] = new[] {
                ("The bath was still warm when they found the body.", "Nước trong bồn tắm vẫn còn ấm khi người ta tìm thấy cái xác."),
                ("Someone took a very, very long bath tonight.", "Tối nay có người tắm rất, rất lâu.") },
            ["G"] = new[] {
                ("Opening night at the gallery. The statue saw everything.", "Đêm khai mạc phòng tranh. Bức tượng đã thấy hết."),
                ("The newest piece in the gallery looked a little too lifelike.", "Tác phẩm mới nhất ở phòng tranh trông giống thật hơi quá.") },
            ["U"] = new[] {
                ("Movie night in the lounge. Nobody remembers the ending.", "Đêm xem phim ở phòng nghỉ. Không ai nhớ đoạn kết."),
                ("The TV in the lounge was still on. Nobody was laughing.", "Ti vi ở phòng nghỉ vẫn mở. Không còn ai cười.") },
            ["V"] = new[] {
                ("Someone was found among the flowers in the sunroom.", "Có người được tìm thấy giữa bồn hoa trong phòng kính."),
                ("Afternoon tea in the sunroom went cold.", "Trà chiều trong phòng kính đã nguội ngắt.") },
            ["D"] = new[] {
                ("Everyone came to dinner. Not everyone left the table.", "Ai cũng tới dự bữa tối. Không phải ai cũng rời bàn ăn."),
                ("Somebody put too much salt in the soup. Or something worse.", "Có người nêm súp quá tay. Hoặc tệ hơn thế.") },
            ["R"] = new[] {
                ("Something heavy was moved in the garage last night.", "Đêm qua có thứ gì đó rất nặng bị dời đi trong nhà xe."),
                ("The garage is for the car. Tonight it was used for something else.", "Nhà xe là để đậu xe. Tối nay nó bị dùng vào việc khác.") },
            ["C"] = new[] {
                ("Someone went down to the cellar for a bottle and stayed.", "Có người xuống hầm rượu lấy một chai và ở lại luôn."),
                ("The cellar light flickered, then went out for good.", "Đèn dưới hầm rượu chập chờn, rồi tắt hẳn.") },
            ["E"] = new[] {
                ("The garden party was lovely until someone stopped admiring the roses.", "Tiệc ngoài vườn rất vui, cho tới khi có người thôi ngắm hoa hồng."),
                ("Something was lying under the tree in the garden. Someone, actually.", "Có thứ gì đó nằm dưới gốc cây trong vườn. Đúng hơn là có ai đó.") },
            ["J"] = new[] {
                ("Fishing off the jetty. Someone caught more than they wanted.", "Câu cá ở cầu tàu. Có người câu được nhiều hơn mình muốn."),
                ("The boat was tied up at the jetty. Its passenger was going nowhere.", "Chiếc thuyền buộc ở cầu tàu. Hành khách của nó chẳng đi đâu nữa.") },
            ["I"] = new[] {
                ("The toy chest in the nursery was closed. Something inside was not a toy.", "Rương đồ chơi trong phòng trẻ đóng chặt. Thứ bên trong không phải đồ chơi."),
                ("Naptime in the nursery. One grown-up never woke up.", "Giờ ngủ trưa ở phòng trẻ. Có một người lớn không bao giờ dậy nữa.") },
            ["Q"] = new[] {
                ("The washing machine finished its spin. Someone else's was over too.", "Máy giặt đã vắt xong. Có người cũng đã xong đời."),
                ("Dirty laundry gets aired on Maple Lane. Tonight it got worse.", "Ở phố Maple, chuyện xấu nhà ai cũng lộ ra. Tối nay còn tệ hơn.") },
            ["1"] = new[] {
                ("The treadmill was still running. Its runner was not.", "Máy chạy bộ vẫn chạy. Người chạy thì không."),
                ("No pain, no gain, said the sign in the home gym. Someone took it too far.", "Tấm biển ở phòng tập ghi: không đau thì không tiến bộ. Có người làm quá tay.") },
            ["2"] = new[] {
                ("The drum kit fell silent in the middle of a solo.", "Bộ trống im bặt giữa đoạn solo."),
                ("Band practice in the music room hit one very wrong note.", "Buổi tập nhạc trong phòng nhạc vấp một nốt sai khủng khiếp.") },
            ["3"] = new[] {
                ("Nobody goes up to the attic. Tonight somebody came down the hard way.", "Chẳng ai lên gác mái. Tối nay có người xuống theo cách khó khăn nhất."),
                ("Something creaked in the attic. It was not the rocking chair.", "Có tiếng cót két trên gác mái. Không phải từ chiếc ghế bập bênh.") },
            ["4"] = new[] {
                ("The pool party had a barbecue, a splash, and one guest who did not come up.", "Tiệc hồ bơi có tiệc nướng, tiếng nước té, và một vị khách không ngoi lên."),
                ("Someone left the grill on by the pool. That was not the worst thing left there.", "Có người quên tắt lò nướng bên hồ bơi. Đó chưa phải thứ tệ nhất bị bỏ lại.") },
            ["Y"] = new[] {
                ("Coins in the fountain, wishes in the air, and a body in the courtyard.", "Đồng xu dưới đài phun nước, điều ước bay lơ lửng, và một cái xác ở sân trong."),
                ("The courtyard fountain was switched off at midnight. So was someone.", "Đài phun nước ở sân trong tắt lúc nửa đêm. Có một người cũng vậy.") },
        };

        // Lines for any room: {0} is the victim's room in lower case, {1} how many people were there (victim included).
        private static readonly (string en, string vi)[] AnyRoomTeasers =
        {
            ("Everybody waved goodnight. One neighbour stayed in the {0}.", "Ai cũng vẫy tay chúc ngủ ngon. Một người hàng xóm ở lại {0}."),
            ("Nobody on Maple Lane locks their door. Maybe somebody should.", "Ở phố Maple chẳng ai khóa cửa. Có lẽ nên khóa."),
            ("Someone came to borrow a cup of sugar and left a body in the {0}.", "Có người sang mượn chén đường và để lại một cái xác ở {0}."),
            ("The doorbell rang twice. Then the {0} went silent.", "Chuông cửa reo hai lần. Rồi {0} lặng ngắt."),
        };

        // Parties, cake and games: not for rooms nobody gathers in.
        private static readonly (string en, string vi)[] GatheringTeasers =
        {
            ("The bake-off practice round ended in the {0}.", "Vòng tập dượt thi bánh kết thúc ở {0}."),
            ("Maple Lane's friendliest party went very quiet in the {0}.", "Bữa tiệc thân thiện nhất phố Maple bỗng im bặt ở {0}."),
            ("Someone brought a cake to the {0}. Someone else brought trouble.", "Có người mang bánh tới {0}. Có người khác mang theo rắc rối."),
            ("A lemon drizzle, a quarrel, and a body in the {0}.", "Một chiếc bánh chanh, một trận cãi vã, và một cái xác ở {0}."),
            ("One party, {1} neighbours, one very bad night.", "Một bữa tiệc, {1} người hàng xóm, một đêm rất tệ."),
            ("The street party moved indoors. Trouble followed it to the {0}.", "Tiệc đường phố dời vào trong nhà. Rắc rối theo vào tận {0}."),
            ("A welcome party for the new neighbour ended in the {0}.", "Tiệc chào hàng xóm mới kết thúc ở {0}."),
            ("Somebody's birthday, somebody's last party. Both in the {0}.", "Sinh nhật của một người, bữa tiệc cuối của một người. Đều ở {0}."),
            ("The cake had three layers. The mystery in the {0} has more.", "Chiếc bánh có ba tầng. Bí ẩn ở {0} còn nhiều tầng hơn."),
            ("Board game night in the {0}. Someone lost for good.", "Đêm chơi cờ ở {0}. Có người thua một ván không thể gỡ."),
        };
        private static readonly HashSet<string> NoGatheringFloors = new HashSet<string> { "W" };

        // A teaser for a victim found in this room. Lines already in `used` are skipped while others are left (one story
        // never repeats a line); the chosen line is added to it.
        public static LocText Teaser(Random rng, RoomData room, int people, HashSet<string> used = null)
        {
            var pool = new List<(string en, string vi)>(AnyRoomTeasers);
            if (!NoGatheringFloors.Contains(room.Floor)) pool.AddRange(GatheringTeasers);
            if (RoomTeasers.TryGetValue(room.Floor, out (string en, string vi)[] own)) pool.AddRange(own);
            List<(string en, string vi)> fresh = used == null ? pool : pool.FindAll(t => !used.Contains(t.en));
            if (fresh.Count == 0) fresh = pool;
            (string en, string vi) pick = fresh[rng.Next(fresh.Count)];
            used?.Add(pick.en);
            return new LocText(string.Format(pick.en, room.Name.en.ToLowerInvariant(), people),
                               string.Format(pick.vi, room.Name.vi.ToLowerInvariant(), people));
        }

        public static List<string> Suspects()
        {
            var list = new List<string>();
            foreach (string id in Catalog.Characters.Keys)
                if (!Catalog.Characters[id].VictimOnly) list.Add(id);
            return list;
        }
    }
}
