# CaseDoku: UI Design

> File Figma, các page trong đó, và các quy tắc giao diện mà Unity đang dùng. Style chi tiết (màu, font, asset) xem `Art_Style.md`; danh sách màn và hành vi xem tab "Màn hình" của Google Sheet (link trong `Game_Design.md`).

## 1. File Figma

**Link:** https://www.figma.com/design/i6ogobJ59j1cGeaxzJBUag/CaseDoku

| Page | Id | Nội dung |
|---|---|---|
| **Skin A · Giao diện** | 90:2 | Bản màu chính thức của mọi màn, chia 6 Section: 0 Nền tảng (`00 Foundations`, `01 Gen Assets`, `02 Unity Export`), 1 Khởi động, menu và các tab, 2 Màn chơi, kết quả và trạng thái, 3 Popup, 4 Case có tay hướng dẫn (16 bước), 5 Next Door asset pack. Trên mỗi frame là `Title/<tên>` và dòng mô tả; ghi chú xanh nằm bên phải |
| **Wireframe** | 49:2 | Bản xám của mọi màn đang có trong game (chép từ Skin A), mỗi màn có vòng số chú thích và bảng mô tả: mục đích, mở từ, thành phần, đi tới. 4 Section giống Skin A (không có phần nền tảng và asset) |
| **Luồng chạy game** | 264:2 | Sơ đồ luồng chạy theo code (khung `Luồng chạy game` 266:2): 6 làn ① Mở app, ② Menu chính, ③ Vào case, ④ Trong ván, ⑤ Nộp và sau khi nộp, ⑥ Mua hàng, quảng cáo, lỗi. Thẻ màn có ảnh nhỏ và link tới frame Skin A; màu ô theo tầng code (Game tím, Core xanh lá, UI xanh dương, SDK xám); hình thoi là rẽ nhánh; ô đen nhảy sang làn khác |
| **Level Editor** | 232:2 | Thiết kế công cụ Level Editor: LE01 màn chính, LE02 mở case, LE03 hai lời giải và menu loại câu |
| Asset · App icon | 277:2 | Icon app (Mascot) và bản xem trước tròn, bo góc, 96px |
| Asset · Đồ vật Next Door (pack 2) | 288:29 | 27 đồ vật sinh bằng AI, kèm loại ô và phòng gợi ý |
| Asset · Nạn nhân | 291:2 | 30 nạn nhân riêng theo chương và atlas xuất cho Unity |

Thư viện vẽ của Skin A nằm trong node chữ ẩn `__skinlib` (90:3), xem `Art_Style.md`.

## 2. Frame chính trên Skin A

| Mã | Màn | Node |
|---|---|---|
| S00 | Loading | 147:2 |
| S01 | Home (và thẻ Daily khi đã xong: 92:177) | 92:2 |
| S02 | Chọn story (Next Door, 2 story sắp ra mắt) | 92:188 |
| S03 | Chọn case | 92:303 |
| S04 | Màn chơi, khung máy dài 1080x2376 | 223:2 |
| S04-7 | Màn chơi Hard 7x7, 11 câu | 223:424 |
| S04-st | Các trạng thái ô | 99:2 |
| S04-G1..G16 | Case có tay hướng dẫn (9 frame tiêu biểu + Note 16 bước EN/VI 260:2989) | 259:2 ... 260:2227 |
| S05, S05-2, S05-3 | How to play (thẻ 1-3, 4-7, 8-12) | 95:2, 212:595, 262:2 |
| S06, S06-2, S06-3 | Dải hint (1 câu; nhiều câu, hết hint; cuộn) | 94:2, 94:555, 94:862 |
| S07 | Hết hint | 95:571 |
| S08 | Hết tim | 95:1113 |
| S09 | Failed | 94:1248 |
| S10 | Solved | 94:1575 |
| S11 | Shop (có Starter pack) | 308:219 |
| S12 | Stats | 96:418 |
| S13 | Daily (bảng xếp hạng, trạng thái offline) | 308:2 |
| S14 | Settings | 98:2 |
| S14-G | Settings trong ván | 224:2 |
| S15 | Tutorial (trang 1/9) | 98:263 |
| S16 | Bộ sưu tập nghi phạm | 98:349 |
| S17 | Xác nhận rời ván | 95:1471 |
| S18 | Popup Exclusive: thiết kế giữ cho sau này, chưa có trong game (chưa có story exclusive) | 96:2 |
| S19 | Cốt truyện | 98:509 |
| S20 | Story mới mở | 98:546 |
| S21 | Quà Daily | 98:906 |
| S22 | Thẻ nghi phạm mới | 98:1259 |
| S23 | Lên rank | 98:1630 |
| S24 | Trạng thái lỗi | 99:214 |
| HDR | Ô tim ở header | 99:250 |
| ND+ | Next Door asset pack; màn mẫu S04-ND+ 247:2 | 245:2 |

Mọi frame của màn chơi (S04, S04-7, S06, S07, S14-G, S17) dùng khung máy dài 1080x2376 và hàng trên mới.

## 3. Quy tắc giao diện

- **Canvas:** 1080 rộng. Màn chơi thiết kế cho khung 1080x2376 (máy dài ~2.2:1); dải 0-100 trên cùng chừa cho thanh trạng thái và camera (Unity dùng Safe Area). Màn menu vẽ 1080x1920.
- **Thanh dưới:** 5 tab bằng nhau Stats, Story, Home, Daily, Shop. Tab đang chọn nổi lên trên một ô vàng; ô này trượt sang tab khác khi bấm.
- **Header các màn menu:** nút Remove ads, ô tim ("9/10"; đang hồi thì dòng dưới "+1 sau 12:30"; 0 tim số đỏ; tim vô hạn thì icon ∞ và thời gian còn lại), ô hint, Settings. Bấm ô tim mở S08.
- **Hàng trên màn chơi:** Undo, đồng hồ, tim, ô Hint (số hint; hết hint thì dấu quảng cáo), bánh răng (S14-G). Cao 112, ở y 128.
- **Dải hint:** chip giấy có bóng đèn và một câu sự thật, xếp thành dòng dưới hàng trên; câu ngắn đứng chung dòng; quá 2 dòng thì cuộn; bàn thu nhỏ nhưng giữ mép dưới.
- **Banner:** dải 320x50 dp giữa đáy, ngay trên vùng an toàn; màn chơi chừa sẵn dải này và đẩy nút Submit lên trên nó. Chưa có SDK hoặc key thì Unity vẽ dải xám "TEST BANNER".
- **Case có tay hướng dẫn:** 4 tấm tối quanh một lỗ sáng viền vàng; lỗ trượt sang mục tiêu kế; bong bóng giấy chứa câu hướng dẫn; bước cần bấm có bàn tay `ui_hand` nhún ở tâm lỗ.
- **Popup:** nền màn phía sau làm tối, khung giấy bo góc. Bảng trượt từ dưới lên dùng cho Settings và S07.
- **Cỡ chữ:** chữ phụ tối thiểu khoảng 26px, chữ đọc chính (manh mối, luật, câu dẫn) 30 đến 36px.
- **Chữ trong game:** tiếng Anh và tiếng Việt từ `Data/Strings.csv`; tên nhân vật trong frame là tên thật trong game (Bram, Dot, Fizz, Nana, Otto, Lou...).
- **Hiệu ứng:** không vẽ trên Figma; làm thẳng trong Unity theo `Art_Style.md` mục 10. Danh sách đầy đủ ở tab "Hiệu ứng" của Google Sheet.

## 4. Kích thước đã kiểm tra

| Thành phần | Kích thước |
|---|---|
| Ô bàn | Easy 5x5 ô 180px, Medium 6x6 ô 160px, Hard 7x7 ô 128px (co theo chiều cao máy) |
| Chip | 150px (6 chip) hoặc 128px (7 chip) |
| Sổ manh mối | Chữ 36, dòng 84; bàn 7x7 có 11 câu thì cuộn |
| Nút Submit | Rộng toàn màn, cao 110px, ngay trên banner |
