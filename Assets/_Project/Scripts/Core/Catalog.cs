using System.Collections.Generic;

namespace CaseDoku.Core
{
    // What standing on an object's cell means (sheet "Manh mối", object table; rule L04/L05).
    public enum CellType
    {
        Floor,  // rug, doormat: you stand on it
        Seat,   // chair, sofa, bed...: you can be placed on it
        Block   // fridge, plant...: nobody can stand there
    }

    public sealed class ObjectInfo
    {
        public readonly string Id;
        public readonly CellType CellType;
        public readonly LocText Name;

        public ObjectInfo(string id, CellType type, string en, string vi)
        {
            Id = id;
            CellType = type;
            Name = new LocText(en, vi);
        }
    }

    public sealed class CharacterInfo
    {
        public readonly string Id;
        public readonly LocText Name;
        public readonly string Color; // shirt colour (Art_Style §6), used for stamps
        public readonly LocText Title; // name and trade on the collection card (S16, S22): "Bram the Butler"
        public readonly bool VictimOnly; // only ever the victim: never a suspect, no collection card

        public CharacterInfo(string id, string en, string vi, string color, string titleEn = null, string titleVi = null,
            bool victimOnly = false)
        {
            Id = id;
            Name = new LocText(en, vi);
            Color = color;
            Title = new LocText(titleEn ?? en, titleVi ?? vi);
            VictimOnly = victimOnly;
        }
    }

    // Shared, case-independent data. Keys match the sprite keys in the skin (item_*, char_*).
    // Lives in code for now; move to a data file when stories start adding their own objects.
    public static class Catalog
    {
        public static readonly IReadOnlyDictionary<string, ObjectInfo> Objects = Index(new[]
        {
            new ObjectInfo("rug",      CellType.Floor, "rug",      "thảm"),
            new ObjectInfo("doormat",  CellType.Floor, "doormat",  "thảm chùi chân"),
            new ObjectInfo("yogamat",  CellType.Floor, "yoga mat", "thảm yoga"),
            new ObjectInfo("picnic",   CellType.Floor, "picnic blanket", "khăn dã ngoại"),
            new ObjectInfo("bathmat",  CellType.Floor, "bath mat", "thảm nhà tắm"),
            new ObjectInfo("chair",    CellType.Seat,  "chair",    "ghế"),
            new ObjectInfo("stool",    CellType.Seat,  "stool",    "ghế đẩu"),
            new ObjectInfo("armchair", CellType.Seat,  "armchair", "ghế bành"),
            new ObjectInfo("sofa",     CellType.Seat,  "sofa",     "sofa"),
            new ObjectInfo("bed",      CellType.Seat,  "bed",      "giường"),
            new ObjectInfo("bench",    CellType.Seat,  "bench",    "ghế băng"),
            new ObjectInfo("boat",     CellType.Seat,  "boat",     "thuyền"),
            new ObjectInfo("beanbag",  CellType.Seat,  "beanbag",  "ghế lười"),
            new ObjectInfo("lounger",  CellType.Seat,  "sun lounger", "ghế tắm nắng"),
            new ObjectInfo("rocker",   CellType.Seat,  "rocking chair", "ghế bập bênh"),
            new ObjectInfo("swing",    CellType.Seat,  "swing",    "xích đu"),
            new ObjectInfo("pouf",     CellType.Seat,  "pouf",     "ghế đôn"),
            new ObjectInfo("fridge",   CellType.Block, "fridge",   "tủ lạnh"),
            new ObjectInfo("plant",    CellType.Block, "plant",    "chậu cây"),
            new ObjectInfo("fan",      CellType.Block, "fan",      "quạt"),
            new ObjectInfo("computer", CellType.Block, "computer", "máy tính"),
            new ObjectInfo("table",    CellType.Block, "table",    "bàn"),
            new ObjectInfo("bookshelf",CellType.Block, "bookshelf","kệ sách"),
            new ObjectInfo("lamp",     CellType.Block, "lamp",     "đèn"),
            new ObjectInfo("tv",       CellType.Block, "television","ti vi"),
            new ObjectInfo("tree",     CellType.Block, "tree",     "cây"),
            new ObjectInfo("bush",     CellType.Block, "bush",     "bụi cây"),
            new ObjectInfo("rock",     CellType.Block, "rock",     "tảng đá"),
            new ObjectInfo("tent",     CellType.Block, "tent",     "lều"),
            new ObjectInfo("well",     CellType.Block, "well",     "giếng"),
            new ObjectInfo("lamppost", CellType.Block, "lamppost", "đèn đường"),
            new ObjectInfo("piano",    CellType.Block, "piano",    "đàn piano"),
            new ObjectInfo("bathtub",  CellType.Block, "bathtub",  "bồn tắm"),
            new ObjectInfo("stove",    CellType.Block, "stove",    "bếp lò"),
            new ObjectInfo("wardrobe", CellType.Block, "wardrobe", "tủ quần áo"),
            new ObjectInfo("barrel",   CellType.Block, "barrel",   "thùng rượu"),
            new ObjectInfo("clock",    CellType.Block, "clock",    "đồng hồ"),
            new ObjectInfo("statue",   CellType.Block, "statue",   "bức tượng"),
            new ObjectInfo("crate",    CellType.Block, "crate",    "thùng gỗ"),
            new ObjectInfo("fountain", CellType.Block, "fountain", "đài phun nước"),
            new ObjectInfo("flowers",  CellType.Block, "flower bed","bồn hoa"),
            // Next Door expansion (2026-11-05 art, Figma "ND+ asset pack" 245:2)
            new ObjectInfo("washer",   CellType.Block, "washing machine", "máy giặt"),
            new ObjectInfo("treadmill",CellType.Block, "treadmill", "máy chạy bộ"),
            new ObjectInfo("drums",    CellType.Block, "drum kit", "bộ trống"),
            new ObjectInfo("guitar",   CellType.Block, "guitar",   "đàn guitar"),
            new ObjectInfo("toychest", CellType.Block, "toy chest", "rương đồ chơi"),
            new ObjectInfo("pooltable",CellType.Block, "pool table", "bàn bi-a"),
            new ObjectInfo("grill",    CellType.Block, "BBQ grill", "lò nướng"),
            new ObjectInfo("mower",    CellType.Block, "lawn mower", "máy cắt cỏ"),
            new ObjectInfo("workbench",CellType.Block, "workbench", "bàn thợ"),
            new ObjectInfo("aquarium", CellType.Block, "fish tank", "bể cá"),
            new ObjectInfo("dresser",  CellType.Block, "dresser",  "tủ ngăn kéo"),
            new ObjectInfo("gnome",    CellType.Block, "garden gnome", "tượng chú lùn"),
            // Next Door item pack 2 (2026-12-02 art, Figma "Story 1 · Item pack 2" 288:29, ArtSource/gen/items2_manifest.json)
            new ObjectInfo("petbed",   CellType.Floor, "pet bed",  "ổ thú cưng"),
            new ObjectInfo("playmat",  CellType.Floor, "play mat", "thảm xốp"),
            new ObjectInfo("kiddiepool",CellType.Floor, "paddling pool", "bể bơi phao"),
            new ObjectInfo("flamingo", CellType.Seat,  "flamingo float", "phao hồng hạc"),
            new ObjectInfo("hammock",  CellType.Seat,  "hammock",  "võng"),
            new ObjectInfo("deckchair",CellType.Seat,  "deck chair", "ghế xếp"),
            new ObjectInfo("rockinghorse",CellType.Seat, "rocking horse", "ngựa bập bênh"),
            new ObjectInfo("chaise",   CellType.Seat,  "chaise longue", "ghế dài"),
            new ObjectInfo("cake",     CellType.Block, "party cake", "bánh kem"),
            new ObjectInfo("buffet",   CellType.Block, "buffet table", "bàn tiệc"),
            new ObjectInfo("balloons", CellType.Block, "bunch of balloons", "chùm bóng bay"),
            new ObjectInfo("gifts",    CellType.Block, "pile of presents", "đống quà"),
            new ObjectInfo("gramophone",CellType.Block, "gramophone", "máy hát"),
            new ObjectInfo("coatrack", CellType.Block, "coat rack", "cây treo áo"),
            new ObjectInfo("mirror",   CellType.Block, "standing mirror", "gương đứng"),
            new ObjectInfo("sink",     CellType.Block, "sink",     "bồn rửa"),
            new ObjectInfo("hutch",    CellType.Block, "china cabinet", "tủ chén"),
            new ObjectInfo("easel",    CellType.Block, "easel",    "giá vẽ"),
            new ObjectInfo("globe",    CellType.Block, "globe",    "quả địa cầu"),
            new ObjectInfo("safe",     CellType.Block, "safe",     "két sắt"),
            new ObjectInfo("winerack", CellType.Block, "wine rack", "kệ rượu"),
            new ObjectInfo("fireplace",CellType.Block, "fireplace", "lò sưởi"),
            new ObjectInfo("birdbath", CellType.Block, "birdbath", "bồn tắm chim"),
            new ObjectInfo("mailbox",  CellType.Block, "mailbox",  "hòm thư"),
            new ObjectInfo("doghouse", CellType.Block, "dog house", "chuồng chó"),
            new ObjectInfo("birdcage", CellType.Block, "birdcage", "lồng chim"),
            new ObjectInfo("bicycle",  CellType.Block, "bicycle",  "xe đạp"),
        }, o => o.Id);

        // In card order: the collection numbers its cards by this list (victims are not cards).
        public static readonly IReadOnlyList<CharacterInfo> CharacterList = new[]
        {
            new CharacterInfo("victim", "Victim", "Nạn nhân", "#9AA0A6", victimOnly: true), // the shared victim of unedited cases
            new CharacterInfo("bram",   "Bram",   "Bram",     "#B5523B",
                "Bram the Butler", "Quản gia Bram"),
            new CharacterInfo("dot",    "Dot",    "Dot",      "#D9738C",
                "Dot the Librarian", "Thủ thư Dot"),
            new CharacterInfo("fizz",   "Fizz",   "Fizz",     "#6E9B4E",
                "Fizz the Prankster", "Fizz Lém Lỉnh"),
            new CharacterInfo("nana",   "Nana",   "Nana",     "#8E7CC3",
                "Nana Pearl", "Bà Nana"),
            new CharacterInfo("otto",   "Otto",   "Otto",     "#3E6D9C",
                "Otto the Fisher", "Ngư dân Otto"),
            new CharacterInfo("lou",    "Lou",    "Lou",      "#2F8F8A",
                "Lou the Painter", "Họa sĩ Lou"),
            new CharacterInfo("rosa",   "Rosa",   "Rosa",     "#D9774E",
                "Rosa the Singer", "Ca sĩ Rosa"),
            new CharacterInfo("gus",    "Gus",    "Gus",      "#8A6E4B",
                "Gus the Mayor", "Thị trưởng Gus"),
            new CharacterInfo("ivy",    "Ivy",    "Ivy",      "#D9A21F",
                "Ivy the Baker", "Thợ bánh Ivy"),
            new CharacterInfo("max",    "Max",    "Max",      "#D8D2C4",
                "Max the Chef", "Đầu bếp Max"),
            new CharacterInfo("sid",    "Sid",    "Sid",      "#5A6B7D",
                "Sid the Hacker", "Tin tặc Sid"),
            new CharacterInfo("mona",   "Mona",   "Mona",     "#B0557E",
                "Mona the Critic", "Nhà phê bình Mona"),
            new CharacterInfo("hank",   "Hank",   "Hank",     "#6B7A3A",
                "Hank the Farmer", "Nông dân Hank"),
            // Six new neighbours (2026-11-05 art)
            new CharacterInfo("pip",    "Pip",    "Pip",      "#E0A43A",
                "Pip the Paperboy", "Cậu giao báo Pip"),
            new CharacterInfo("june",   "June",   "June",     "#5FA38C",
                "June the Gardener", "Người làm vườn June"),
            new CharacterInfo("theo",   "Theo",   "Theo",     "#4C6FA8",
                "Theo the Coach", "Huấn luyện viên Theo"),
            new CharacterInfo("bea",    "Bea",    "Bea",      "#C98BB9",
                "Bea the Drummer", "Tay trống Bea"),
            new CharacterInfo("omar",   "Omar",   "Omar",     "#7C8B4A",
                "Omar the Handyman", "Thợ sửa Omar"),
            new CharacterInfo("wren",   "Wren",   "Wren",     "#E07A6B",
                "Wren the Lifeguard", "Cứu hộ Wren"),
            // One victim per hand-made case (2026-12-02 art, Figma "Nạn nhân riêng", ArtSource/victims): Easy 1-10, Medium 1-10, Hard 1-10.
            new CharacterInfo("basil",  "Basil", "Basil", "#7F8FA8", "Basil, the postman", "Người đưa thư Basil", victimOnly: true),
            new CharacterInfo("tilly",  "Tilly", "Tilly", "#B79AA3", "Tilly, the babysitter", "Cô giữ trẻ Tilly", victimOnly: true),
            new CharacterInfo("ned",    "Ned",   "Ned",   "#8E9384", "Ned, the grumpy neighbour", "Ông hàng xóm khó tính Ned", victimOnly: true),
            new CharacterInfo("peg",    "Peg",   "Peg",   "#9C93B0", "Peg, head of the parents' club", "Trưởng hội phụ huynh Peg", victimOnly: true),
            new CharacterInfo("alf",    "Alf",   "Alf",   "#7D97A0", "Alf, the plumber", "Thợ sửa ống nước Alf", victimOnly: true),
            new CharacterInfo("bess",   "Bess",  "Bess",  "#8FA39A", "Bess, the librarian", "Cô thủ thư Bess", victimOnly: true),
            new CharacterInfo("moe",    "Moe",   "Moe",   "#A9B3B8", "Moe, the ice-cream man", "Người bán kem Moe", victimOnly: true),
            new CharacterInfo("ruth",   "Ruth",  "Ruth",  "#A3A88E", "Ruth, the flower lady", "Bà trồng hoa Ruth", victimOnly: true),
            new CharacterInfo("walt",   "Walt",  "Walt",  "#6F7E6A", "Walt, the neighbourhood watch", "Bảo vệ khu phố Walt", victimOnly: true),
            new CharacterInfo("edie",   "Edie",  "Edie",  "#B3A08E", "Edie, the landlady", "Chủ nhà trọ Edie", victimOnly: true),
            new CharacterInfo("clem",   "Clem",  "Clem",  "#8C8FA6", "Clem, the contest judge", "Giám khảo cuộc thi bánh Clem", victimOnly: true),
            new CharacterInfo("fern",   "Fern",  "Fern",  "#A89A86", "Fern, the new baker in town", "Chủ tiệm bánh mới Fern", victimOnly: true),
            new CharacterInfo("kit",    "Kit",   "Kit",   "#9DA7B5", "Kit, the baker's apprentice", "Thợ phụ làm bánh Kit", victimOnly: true),
            new CharacterInfo("gigi",   "Gigi",  "Gigi",  "#B08FA0", "Gigi, the contest host", "MC cuộc thi Gigi", victimOnly: true),
            new CharacterInfo("cy",     "Cy",    "Cy",    "#8E9A8A", "Cy, the food writer", "Nhà báo ẩm thực Cy", victimOnly: true),
            new CharacterInfo("milo",   "Milo",  "Milo",  "#B9BEC4", "Milo, the milkman", "Người giao sữa Milo", victimOnly: true),
            new CharacterInfo("abe",    "Abe",   "Abe",   "#8C9A78", "Abe, the strawberry farmer", "Ông chủ trại dâu Abe", victimOnly: true),
            new CharacterInfo("prue",   "Prue",  "Prue",  "#9A8FA8", "Prue, the cake critic", "Nhà phê bình bánh Prue", victimOnly: true),
            new CharacterInfo("benny",  "Benny", "Benny", "#8EA0B0", "Benny, the paperboy", "Cậu bé giao báo Benny", victimOnly: true),
            new CharacterInfo("hazel",  "Hazel", "Hazel", "#A0A6B4", "Hazel, last year's champion", "Cựu quán quân Hazel", victimOnly: true),
            new CharacterInfo("rufus",  "Rufus", "Rufus", "#8E7F96", "Rufus, the party host", "Ông chủ bữa tiệc Rufus", victimOnly: true),
            new CharacterInfo("opal",   "Opal",  "Opal",  "#5E5D66", "Opal, the rich widow", "Bà góa giàu có Opal", victimOnly: true),
            new CharacterInfo("hugo",   "Hugo",  "Hugo",  "#5E6676", "Hugo, the lawyer", "Luật sư Hugo", victimOnly: true),
            new CharacterInfo("vera",   "Vera",  "Vera",  "#8F7D8C", "Vera, the art collector", "Nhà sưu tầm tranh Vera", victimOnly: true),
            new CharacterInfo("ozzy",   "Ozzy",  "Ozzy",  "#4E4A5E", "Ozzy, the party magician", "Ảo thuật gia Ozzy", victimOnly: true),
            new CharacterInfo("lena",   "Lena",  "Lena",  "#9AA6B8", "Lena, the piano teacher", "Cô giáo piano Lena", victimOnly: true),
            new CharacterInfo("gil",    "Gil",   "Gil",   "#4E5D78", "Gil, the retired captain", "Thuyền trưởng về hưu Gil", victimOnly: true),
            new CharacterInfo("ada",    "Ada",   "Ada",   "#8A8F80", "Ada, the clockmaker", "Kỹ sư đồng hồ Ada", victimOnly: true),
            new CharacterInfo("felix",  "Felix", "Felix", "#B5A88A", "Felix, the heir", "Người thừa kế Felix", victimOnly: true),
            new CharacterInfo("dex",    "Dex",   "Dex",   "#5E6676", "Dex, the card player", "Tay chơi bài Dex", victimOnly: true),
        };

        public static readonly IReadOnlyDictionary<string, CharacterInfo> Characters = Index(CharacterList, c => c.Id);

        // Floor keys of rooms in the open air (Art_Style §5): Garden, Jetty, Courtyard, Pool. Clue C25 reads them.
        private static readonly HashSet<string> OutdoorFloors = new HashSet<string> { "E", "J", "Y", "4" };

        public static bool IsOutdoorFloor(string floor) => floor != null && OutdoorFloors.Contains(floor);

        public static CellType CellTypeOf(string objectId) =>
            string.IsNullOrEmpty(objectId) || !Objects.TryGetValue(objectId, out ObjectInfo o) ? CellType.Floor : o.CellType;

        public static string ObjectName(string id, Lang lang) =>
            Objects.TryGetValue(id, out ObjectInfo o) ? o.Name.Get(lang) : id;

        public static string CharacterName(string id, Lang lang) =>
            Characters.TryGetValue(id, out CharacterInfo c) ? c.Name.Get(lang) : id;

        private static Dictionary<string, T> Index<T>(IEnumerable<T> items, System.Func<T, string> key)
        {
            var d = new Dictionary<string, T>();
            foreach (T item in items) d[key(item)] = item;
            return d;
        }
    }
}
