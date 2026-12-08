# CaseDoku: Art Style (Skin A · Paper Dossier)

> **Mục đích:** ghi lại style đã chốt để phiên sau (và lúc dựng Unity) làm đúng skin mà không cần mở lại chat cũ.
> **Cập nhật:** 2026-10-15. Chủ dự án chốt **style A "Paper Dossier"** (giấy cắt phẳng, hồ sơ vụ án) và dùng bản **bàn chơi có nền sàn**.
> **Đọc kèm:** `UI_Design.md` (danh sách màn, node id).

## 1. Ở đâu trên Figma

File: https://www.figma.com/design/i6ogobJ59j1cGeaxzJBUag/CaseDoku (fileKey `i6ogobJ59j1cGeaxzJBUag`)

| Page / frame | Id | Nội dung |
|---|---|---|
| **Skin A · Giao diện** | page 90:2 | Bản skin đầy đủ của mọi màn, chia Section theo nhóm màn; page Wireframe là bản xám của cùng các màn |
| `00 Foundations` | 100:2 | Màu, chữ, nút và control, 41 icon, 14 nhân vật, 16 đồ vật, 24 kiểu sàn (bản 2026-10-15; bản đủ 20 nhân vật, 30 sàn xem frame `02 Unity Export` 133:2 và ND+ 245:2) |
| `01 Gen Assets` | 101:2 | Ảnh gen gốc: đồ vật (bản đã tách nền và bản nền chroma), 4 bìa case, ghi chú prompt |
| `02 Unity Export` | 133:2 | 3 atlas để xuất sprite cho Unity: nhân vật 256px, sàn 312px, icon 96px trắng (xem mục 9) |
| `__skinlib` (text ẩn, khóa) | 90:3 | Thư viện vẽ dùng chung, xem mục 7 |

## 2. Màu (token)

| Token | Hex | Dùng cho |
|---|---|---|
| `bg` | #EADBB8 | Nền màn (giấy manila) |
| `surface` | #FBF5E6 | Mặt thẻ, nút phụ |
| `paper2` | #F3E8CF | Thẻ phụ, ô thống kê |
| `ink` | #1F2A44 | Chữ chính, viền, nút chính, thanh dưới |
| `ink2` | #3A4560 | Mực phụ |
| `muted` | #6F6650 | Chữ phụ |
| `line` | #CDBE98 | Đường kẻ, ô khóa |
| `accent` | #C8473A | Đỏ con dấu: X người chơi, badge, tag VICTIM / MURDERER |
| `sel` | #E9B949 | Vàng chọn: chip đang chọn, nút CTA vàng, ô hint |
| `folder` / `folderDk` | #D7B577 / #C9A562 | Bìa hồ sơ, tab |
| `green` | #4F7D4A | Thành công: SOLVED, case đã phá |
| `heart` | #C8473A | Tim |
| `bulb` | #D9A21F | Hint |
| `blue` | #9DB7D5 | Đường kẻ dòng ở sổ manh mối |

## 3. Chữ

Cả 3 font đều là Google Fonts, giấy phép OFL, dùng được trong game.

| Vai trò | Font | Cỡ tham khảo (canvas 1080) |
|---|---|---|
| Tiêu đề, số, nút lớn | **Alfa Slab One** | 44 đến 128 |
| Thân bài, manh mối | **Zilla Slab** Medium / SemiBold / Bold / Italic | 30 đến 38 (chữ phụ tối thiểu 26) |
| Nhãn, tag, tên phòng, con dấu | **Courier Prime** Bold, giãn chữ 4–12% | 22 đến 34 (tag nhỏ trong ô bàn có thể 16 đến 20) |

Quy tắc cỡ chữ trên điện thoại (chốt 2026-11-01 sau khi chủ dự án thấy nhiều chữ quá bé): chữ cần đọc kỹ (manh mối, luật, câu dẫn case) 30 đến 35; chữ phụ (chú thích nút, nhãn, dòng giờ hồi tim, tag) không dưới khoảng 26; chữ trong ô bàn tính theo cỡ ô (tên người 15% cạnh ô, tên phòng 16%).

Chữ trong game là tiếng Anh. **Đã kiểm tra dấu tiếng Việt (2026-10-15):** Alfa Slab One đủ; Zilla Slab (mọi kiểu) và Courier Prime Bold thiếu khoảng 45 ký tự (ơ, ư, ạ, ả, ấ...). Đã chọn (bước 3): khi chơi tiếng Việt, Theme đổi cả bộ font sang **Roboto Slab** (Apache 2.0; thay Zilla Slab) và **IBM Plex Mono Bold** (OFL; thay Courier Prime). File ở `ArtSource/fonts/`. Các frame tài liệu dùng Inter cho chú thích tiếng Việt.

## 4. Ngôn ngữ thành phần

- **Thẻ, nút:** viền `ink` 3px, bo 8–14px, **bóng cứng** lệch xuống 6px, màu `ink`, không blur. Popup dùng bóng 10px. Sang Unity làm thành sprite 9-slice (viền và bóng nằm sẵn trong sprite).
- **Nút:** primary (nền ink, chữ kem), gold (nền vàng, chữ ink), secondary (nền kem), danger (nền đỏ), disabled (nền #DDD0B0, chữ #A79B78, không có bóng), ghost (chỉ có chữ).
- **Popup:** thẻ kem, tiêu đề Alfa ở giữa, gạch đỏ 80x6 dưới tiêu đề, nút X vuông đặt chồng lên góc trên phải. Nền phía sau là màn thật, phủ `ink` với độ mờ 78%.
- **Bảng trượt từ dưới lên:** bo góc trên 36px, có thanh kéo `line` ở trên.
- **Header:** ô tim (icon tim và số), ô hint, nút Settings; Story, Shop, Stats, Daily có thêm nút Remove ads ở bên trái.
- **Thanh dưới:** nền `ink`, cao 180px, 5 tab bằng nhau (Stats, Story, Home, Daily, Shop). **Tab đang chọn nổi lên thành ô vàng** (200x196, nhô 54px trên thanh, viền mực, bóng cứng); icon và chữ của nó nhấc lên, to hơn, màu mực. Bấm tab khác thì ô vàng trượt ngang sang (nảy nhẹ) và tab cũ hạ xuống, icon và chữ màu kem. Chủ dự án chốt 2026-10-15; các frame skin A đã vẽ lại theo kiểu này (hàm `navbarRaised` trong `__skinlib`).
- **Chi tiết hồ sơ vụ án:** con dấu xoay ±8° (UNSOLVED, SOLVED, CASE CLOSED, DONE, NEW CASE FILE), tab bìa hồ sơ, kẹp giấy, thẻ nghi phạm kiểu ảnh căn cước có thước chiều cao (S22).
- **Sổ manh mối:** thẻ index có dòng kẻ xanh và lề đỏ. Câu đã xong thì gạch ngang và mờ đi; câu của chip đang chọn được tô vàng.

## 5. Bàn chơi

- Khung bàn nền `ink`, đệm 12px, bo 10px. Kẻ ô `ink` 22% dày 2px. Tường giữa hai phòng `ink` dày max(4, 4% cỡ ô).
- **Mỗi phòng một kiểu sàn.** Họa tiết vẽ trên ô 156x156, liền mạch qua các ô. Mỗi ô được cắt gọn trong khung (clip) để họa tiết không lấn sang phòng bên. Họa tiết chỉ đậm hơn màu sàn 6–20%.
- **Nhãn phòng:** tag `ink`, chữ Courier Prime Bold in hoa, đặt ở góc trên trái ô đầu tiên của phòng.
- **Người đã đặt:** chân dung chiếm 68% ô, có bóng nhẹ, tag tên `ink` ở dưới.
- **Dấu và ghi chú:**
  - X người chơi đánh: màu đỏ, mờ 85%.
  - X auto-mark: màu `ink`, mờ 28%.
  - Ghi chú bút chì: tối đa 4 chân dung nhỏ, nếu nhiều hơn thì hiện "+n".
- **Hint:**
  - Hint nấc 2: ô còn khả thi có nền vàng 28% và viền đứt nét; ô đã bị loại phủ `ink` 42%.
  - Hint nấc 3 khóa ô: hiện một khóa tròn ở góc chân dung.
- **Báo lỗi:**
  - Màn Failed: ô sai phủ đỏ 28% và có viền đỏ.
  - Không đặt đè được: viền đỏ và mũi tên "rung".
- Bảng 12 trạng thái ô nằm ở frame `S04 Các trạng thái ô`.

### 30 kiểu sàn (khóa phòng: tên · họa tiết · màu)

**Trong nhà (14):** H Hall · planksH · #EDD6AC, K Kitchen · checker · #DCE7E8, O Office · carpet · #EED3C3, P Parlor · parquet · #E6E3C4, B Bedroom · planksV · #E5DCEC, L Library · bricks · #DCDFD3, C Cellar · stone · #D5D8DC, S Study · herring · #E3C9A0, W Bathroom · hex · #D6E4E0, G Gallery · terrazzo · #E8E2D6, U Lounge · stripe · #DCCBE0, V Sunroom · diag · #DCE5CF, D Dining · basket · #E9D3B4, R Garage · concrete · #D3D1CB.

**Ngoài trời (10):** E Garden · grass · #B7D095, F Meadow · meadow · #C5D8A0, T Trail · dirt · #D9BC90, M Swamp · mud · #A7906F, A Lake · water · #9FC9D6, N Beach · sand · #EEDCAA, Y Plaza · cobble · #CFC7B6, X Path · gravel · #D3CCBE, Z Snow · snow · #EEF2F3, J Jetty · jetty · #C9A673.

**Next Door mở rộng (6, thêm 2026-11-05, vào Unity 2026-11-10):** I Nursery · dots · #F2E1B6, Q Laundry · smalltile · #D9E5EA, 1 Home Gym · puzzle · #C5CEC2, 2 Music Room · herring · #E9CDB8, 3 Attic · attic · #DDC49F, 4 Pool · pooltile · #BCDCE3 (ngoài trời).

Tên phòng nên ngắn, tối đa khoảng 8 ký tự in hoa; tên dài sẽ tràn ở ô 7x7. Vì vậy "Conservatory" đã đổi thành "Sunroom".

## 6. Nhân vật, đồ vật, bìa case

**Nhân vật (20, vector; 6 hàng xóm mới từ 2026-11-05):** chân dung bán thân trong khung 200x200, phẳng, không viền. Nhận diện bằng **bóng dáng** (mũ, tóc, kính, râu) cộng **màu áo riêng**. Tên đều là tạm.

| Key | Tên | Dấu nhận diện | Màu áo |
|---|---|---|---|
| victim | Victim | mắt X, tóc xám | #9AA0A6 |
| bram | Bram | mũ quả dưa, ria lớn | #B5523B |
| dot | Dot | búi tóc, kính tròn | #D9738C |
| fizz | Fizz | tóc dựng gai, lông mày nhếch | #6E9B4E |
| nana | Nana | tóc xoăn trắng, chuỗi ngọc | #8E7CC3 |
| otto | Otto | mũ len đỏ, râu quai nón | #3E6D9C |
| lou | Lou | mũ nồi, tóc bob | #2F8F8A |
| rosa | Rosa | tóc xù tròn, khuyên vàng | #D9774E |
| gus | Gus | hói, lông mày rậm, nơ đỏ | #8A6E4B |
| ivy | Ivy | tóc tết hai bên, băng đô, tàn nhang | #D9A21F |
| max | Max | mũ đầu bếp, ria, khăn đỏ | #D8D2C4 |
| sid | Sid | mũ hoodie trùm đầu | #5A6B7D |
| mona | Mona | tóc búi cao, kính mắt mèo, son đỏ | #B0557E |
| hank | Hank | mũ nồi dẹt, tóc mai, râu lún phún | #6B7A3A |
| pip | Pip | mũ lưỡi trai xanh ngọc đội lệch | #E0A43A |
| june | June | tóc đỏ búi lệch, kẹp vàng, tàn nhang | #5FA38C |
| theo | Theo | tóc xoăn đen, kính vuông | #4C6FA8 |
| bea | Bea | tóc bob đen, băng đô đỏ | #C98BB9 |
| omar | Omar | hói, tóc mai, ria, nơ đỏ | #7C8B4A |
| wren | Wren | tóc vàng dài, má hồng | #E07A6B |


**Đồ vật (53, ảnh gen, PNG nền trong suốt 512px):**
- Trong nhà (16 từ 2026-10-15, thêm 17 ngày 2026-10-29): fridge, plant, fan, computer, chair, bed, sofa, rug, lamp (đèn cây), armchair, stool, table, bookshelf, tv, doormat, piano, bathtub, stove, wardrobe, barrel, clock, statue, crate.
- Ngoài trời: tree, bush, rock, boat, bench, tent, lamppost (đèn đường, trước đây là key `lamp`), well, fountain, flowers.
- Next Door mở rộng (20, gen 2026-11-05, vào Unity 2026-11-10; Figma `01 Gen Assets` mục "ITEMS 2026-11-05"): sàn yogamat, picnic, bathmat; ghế beanbag, lounger, rocker, swing, pouf; chặn ô washer, treadmill, drums, guitar, toychest, pooltable, grill, mower, workbench, aquarium, dresser, gnome.
- Rug và doormat là sàn, đặt người lên được. Chair, stool, armchair, sofa, bed, bench, boat là đồ ngồi được. Còn lại là đồ chặn ô. Luật đúng cho từng đồ xem trong sheet.
- Trên bàn, đồ vật chiếm 68% ô (rug 92%) và có bóng nhẹ.

**Bìa case (ảnh gen 1264x848):** nextdoor, story2 (bến cảng, hải đăng), story3 (dinh thự), deadcove (vịnh có tảng đá đầu lâu). Khi dùng thì cắt 5% viền giấy ở mỗi cạnh. Bìa Next Door có dòng chữ "POLICE LINE DO NOT CROSS" do AI thêm.

**Ảnh splash (màn S00 Loading, gen 2026-10-15):** ngôi nhà phố hai tầng lúc nửa đêm, cắt dọc như nhà búp bê: 6 phòng sáng đèn (phòng khách, bếp, phòng ngủ, thư phòng, thư viện, sảnh), mỗi phòng một bóng người; một chiếc khăn đỏ là điểm nhấn duy nhất; trăng và sao ở trên, dây phong tỏa vàng và dải tối ở dưới. Ý: "mỗi phòng một bí mật", đúng luật chơi. Ảnh 768x1376 (model trả về nhỏ hơn yêu cầu 1152x2048); khi dùng thì cắt 2% viền giấy mỗi cạnh. Bản gốc nằm trong `01 Gen Assets` (node 146:2).

**File trong repo:** `ArtSource/gen/items/*.png` (đã tách nền), `ArtSource/gen/items_raw/*.png` (bản gốc nền chroma), `ArtSource/gen/covers/*.png`, `ArtSource/gen/splash/splash_house.png`.

## 7. Cách gen thêm asset cùng style

1. **Gen:** dùng `generate_image` của Figma MCP với model `gemini-3.1-flash-image`. Mỗi lần gọi tốn AI credit của chủ dự án; đến 2026-11-05 đã dùng khoảng 61 lượt (22 đến 2026-10-15, lượt thứ 22 là ảnh splash; 17 item ngày 2026-10-29; 22 lượt ngày 2026-11-05 cho 20 item Next Door mở rộng, gồm 2 lượt gen lại). Gửi tối đa khoảng 3 lệnh gen cùng lúc: 19 lệnh song song làm đứt kết nối Figma MCP. Không truyền `nodeId`, vì đặt vào node có sẵn bị lỗi "SGS place-asset". Ảnh sẽ rơi vào page đầu tiên ("Style demo"); chuyển nó sang `01 Gen Assets`.
2. **Prompt chung:** "flat cut-paper illustration style, matte colors, no black outlines, soft paper grain texture, simple geometric shapes, muted vintage palette (…màu cụ thể…)".
   - Đồ vật: "as a game item icon, slight top-down three-quarter view, centered, fills about 70% of the frame, small soft shadow under it. Isolated on a perfectly flat solid pure green background (#00FF00) with no gradient, no floor, no other objects, no text". Vật có màu xanh lá thì đổi nền thành #FF00FF.
   - Bìa: "for a cozy mystery puzzle game case cover, mid-century noir poster style, layered paper shapes… No text, no people, landscape composition", kích thước 1536x1024.
   - Splash dọc: "Vertical mobile game splash art… dollhouse cross-section… leaving plenty of calm empty sky at the top… a calm dark empty band along the bottom edge… No text… portrait 9:16", yêu cầu 1152x2048. Chừa trời trống phía trên cho logo và dải tối phía dưới cho thanh tiến độ.
3. **Tách nền:** tải ảnh gốc bằng `download_assets`, rồi chạy `python -I ArtSource/tools/chroma_key.py <thư mục ảnh gốc> <thư mục ra>`. Script tự nhận nền xanh lá hay hồng tím từ 4 góc ảnh, tính độ trong suốt, khử viền màu nền, cắt sát vật, đặt vào ô vuông và thu về 512px. Kiểm tra bằng `ArtSource/tools/preview_sheet.py`.
4. **Đưa lên Figma:** `upload_assets` với `currentPageId` 90:2, gửi file bằng multipart (`file=@x.png`). Lấy `imageHash` trong kết quả rồi thêm vào `ITEM_HASH` của thư viện.

## 8. Thư viện `__skinlib` (dựng màn bằng code)

Toàn bộ skin được vẽ bằng code qua `use_figma`. Thư viện là mã nguồn của `async function LIB(figma)`, lưu trong text node ẩn 90:3 trên page Skin A.

- **Nạp:** `const L = await (new Function('return ' + (await figma.getNodeByIdAsync('90:3')).characters)())(figma);`
- **Hàm chính:**
  - Token và nền tảng: `T` (màu), `F` (font), `CH` (nhân vật), `FLOOR` / `ROOMC` / `RN` (sàn).
  - Bàn chơi: `board(p,x,y,{map,items,people,auto,xs,notes,possible,wrong,size})`, `gameScreen(...)`.
  - Khung màn: `header`, `navbar`, `popup`, `sheet`, `dim`.
  - Thành phần: `button`, `card`, `pill`, `cover`, `portrait`, `itemImg`, `stamp`, `progress`, `toggle`.
- **Sửa thư viện:** đọc text, thay chuỗi hoặc chèn code ngay trước `return {` cuối cùng (khai báo function sau sẽ đè function trước), mở khóa node, ghi lại, rồi khóa lại.
- **Đọc ra ngoài:** `use_figma` chỉ trả về tối đa khoảng 20KB mỗi lần, nên phải cắt chuỗi làm 3 phần.
- Hình vẽ SVG của nhân vật, icon và họa tiết sàn đều nằm trong thư viện này. Đây là nguồn để xuất sprite cho Unity.

## 10. Chuyển động (chốt 2026-10-22, bước 9b)

Ngôn ngữ chuyển động của skin A là **giấy và con dấu**: vật nhẹ, có quán tính, chạm xuống thì nảy một nhịp rồi nằm yên. Không lấp lánh, không phát sáng neon.

- **Đóng dấu:** con dấu bắt đầu to gấp 2,2 đến 2,4 lần, xoay lệch khoảng -20 độ, đập xuống trong 0,3 giây (OutBack) về góc nghiêng của nó; cùng lúc bung một chùm mảnh giấy. Dùng cho CASE CLOSED, HARD CASE, DONE, ô ngày Daily khi nhận.
- **Xuất hiện:** phóng từ 0 hoặc 0,85 lên 1 (OutBack), các phần tử cách nhau 0,03 đến 0,05 giây; lưới bàn mọc theo sóng chéo từ góc trên trái.
- **Đặt / chạm:** bẹp (1,2 x 0,8) rồi nảy về (OutElastic nhẹ), 0,25 đến 0,35 giây. Gỡ: thu về 0 trong 0,15 giây (InBack).
- **Chọn (chip nhân vật):** thẻ nổi lên 12px và phóng 1,05 lần (OutBack, 0,2 giây), thẻ bỏ chọn hạ về (OutQuad); mỗi lần bấm chân dung bẹp 1,2 x 0,8 rồi nảy về (`UiFx.Squash`). Vẫn đổi nền `card_sel`.
- **Bay về ví:** món thưởng (bóng đèn, tim) bật ra quanh chỗ nhận (0,25 giây, OutBack), cách nhau 0,08 giây bay về ô đếm (0,5 giây, InCubic, nhỏ dần còn 0,6); ô đếm nảy và tăng một nấc mỗi món tới.
- **Tia giấy (S21):** `ui_fx_rays`, 16 cánh trắng mờ dần ra mép như tranh cổ động in, tô `sel` 60%, xoay chậm 12 độ/giây sau phần thưởng. Không phát sáng.
- **Hạt:** mảnh giấy chữ nhật nhỏ và sao giấy theo màu token (`sel`, `accent`, `green`, `paper2`, `ink`), bung ra rồi rơi theo trọng lực, xoay, mờ dần; tối đa khoảng 16 hạt một lần.
- **Số:** đếm tăng dần 0,4 đến 0,6 giây (OutCubic), xong thì nảy nhẹ một nhịp.
- **Mời bấm:** "thở" 1,0 đến 1,05 lần, chu kỳ khoảng 1,4 giây; chỉ cho nút chính đang chờ (OPEN CASE, PLAY, CLAIM), không cho cả màn.
- **Asset:** hạt giấy `ui_fx_slip`, `ui_fx_curl`, `ui_fx_star` vẽ bằng `make_fx` trong `ArtSource/tools/export_unity_art.py` (trắng, tô màu khi dùng). Âm thanh đóng dấu `stamp_thock.ogg` và bàn xuất hiện `board_enter.ogg` đều tạo bằng AI (xem `Assets/_Project/Audio/SOURCES.md`).
- **Thời gian:** mọi hiệu ứng dùng thời gian thực (vẫn chạy khi đồng hồ ván dừng vì popup) và không chặn thao tác; bấm tiếp thì hiệu ứng nhảy tới trạng thái cuối.

## 9. Sang Unity: asset (đã làm 2026-10-15)

- **Quy trình:** frame `02 Unity Export` (133:2) trên page Skin A có 3 atlas dựng bằng `__skinlib`: `atlas_char` (7x3 ô 256, 20 nhân vật), `atlas_floor` (8x4 ô 312, 30 sàn, gồm màu nền và họa tiết), `atlas_icon` (10x4 ô 96, icon màu trắng). Xuất mỗi atlas bằng `download_assets` (png, scale 1). **`download_assets` luôn render kèm nền** (frame cha, hoặc màu canvas nếu frame trong suốt), nên atlas nhân vật và icon phải xuất 2 lần: tô nền atlas đen rồi xuất, tô trắng rồi xuất, lưu thành `ArtSource/export/matte/<char|icon>_black.png` và `_white.png`, xong trả nền về rỗng. Script tự tính alpha từ chênh lệch 2 ảnh. Atlas sàn phủ kín nên xuất 1 lần là đủ. Sau đó chạy `python -I ArtSource/tools/export_unity_art.py`. Script cắt atlas, vẽ sprite 9-slice bằng PIL, chép đồ vật, bìa và font vào `Assets/_Project/Art/`. Thứ tự key trong script phải khớp thứ tự `L.CH`, `L.FLOOR`, `L.IC` của thư viện.
- **Thêm nhân vật, sàn hay icon:** dựng lại frame 02 bằng `use_figma` (xem code ở mục 8, vẽ lần lượt `L.charSVG`, `L.floorSVG`, `L.icon(..., '#FFFFFF')`), xuất lại atlas, thêm key vào script, chạy script, rồi bấm Build Skin trong Unity.
- **Font:** `ArtSource/fonts/*.ttf` tải từ repo google/fonts (OFL). Font asset TMP do **CaseDoku > Build Skin** tạo.
- **Sprite 9-slice** (viền và bóng cứng nằm sẵn trong ảnh, viền 9-slice ghi trong `Art/UI/borders.json`): card, card_flat, card_paper2, card_sel, popup, sheet (bo góc trên), btn_primary, btn_gold, btn_secondary, btn_danger, btn_disabled, tag, round_white, circle_white, ring_white (3 cái cuối màu trắng để tô bằng `Image.color`).
- Đặt tên trong Unity: `char_<key>`, `floor_<khóa phòng>`, `icon_<key>`, `item_<key>`, `cover_<key>`, `ui_<key>`. `Theme` tra theo key, bỏ tiền tố.
