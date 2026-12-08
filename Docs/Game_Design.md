# CaseDoku: Game Design

> Tóm tắt thiết kế game, khớp với bản hiện tại.
> **Cập nhật:** 2026-10-14. Bổ sung 2026-10-22: loại câu C17 đến C21, câu ghép 3 vế, công thức level Hard (chi tiết ở Architecture mục 3). Bổ sung 2026-11-01: giữ ván dở khi app bị đóng, ẩn ghi chú của người đã đặt, sửa mục tim theo T06/T07. Bổ sung 2026-11-05: hàng trên màn chơi mới, menu bánh răng trong ván, Chơi lại (G34), kéo chip (G33). Bổ sung 2026-11-16: case đầu có tay hướng dẫn (F01, S04-G), Tutorial 9 trang hiện sau case đó, bỏ T07.
> **Nguồn chuẩn là Google Sheet**, không phải file này: [CaseDoku game design](https://docs.google.com/spreadsheets/d/1Jdulwr_XVIodsKpBO4C4UbZtWhtZKB09vvbX-qbOpWs/edit) (tên file trên Drive vẫn là "EconomyCaseDoku"). Khi file này và sheet lệch nhau, sheet đúng.
> **Đọc kèm:** `UI_Design.md` (Figma), `Architecture.md` (code, đã dựng lại theo thiết kế này).

## 0. Sheet có những tab nào

| Tab | Nội dung |
|---|---|
| Tổng quan | Game là gì, nội dung hiện có |
| Luật chơi | Bàn, luật đặt, hung thủ, Submit, thắng, thua (L01 đến L21) |
| Manh mối | Các loại câu (C01 đến C26), cách trình bày sổ (R01 đến R07), bảng 80 đồ vật |
| Gameplay | Bố cục màn chơi, công cụ, sổ manh mối, màn Solved và Failed (G01 đến G34) |
| Hint | 1 hint = 1 câu sự thật; nguồn hint (H01 đến H21) |
| Tim | Thể lực (T01 đến T31) |
| Nội dung | Story, độ khó, mở khóa, Daily, XP, rank, thống kê, bộ sưu tập (N01 đến N34) |
| Màn hình | Danh sách màn (S00 đến S24, S04-G, S14-G...) và các luồng chính |
| Hiệu ứng | Mọi chuyển động, âm thanh và rung (FX01 đến FX50) |
| Kiếm tiền | Gói IAP và quảng cáo |
| Analytics | Sự kiện và user property gửi lên Firebase / GA4 |
| Tham số | Mọi con số (chữ xanh là số nhập tay) |
| Dữ liệu level | Định dạng file case JSON, dữ liệu chung, kiểm tra, nơi lưu |

Cột Trạng thái ở mọi tab: **Chốt** (đã quyết, có trong game), **Chưa làm** (đã thiết kế, chưa có trong game).

## 1. Định hướng

- Mobile dọc, chơi offline. Hai ngôn ngữ EN và VI, chọn trong Settings, mỗi lúc chỉ hiện một ngôn ngữ.

## 2. Luật chơi

- Bàn N x N chia phòng: Easy 5x5, Medium 6x6, Hard 7x7. Có N nhân vật, tính cả nạn nhân.
- Mỗi hàng và mỗi cột có đúng 1 người.
- "Beside" là ô kề trên, dưới, trái, phải; không tính chéo, tường chặn beside. "With" là cùng phòng; "alone" là trong phòng không còn ai khác.
- Ba loại ô có đồ: **sàn** (thảm, đứng được), **đặt lên được** (ghế, ghế đẩu, ghế bành, sofa, giường), **chặn ô** (tủ lạnh, quạt, chậu cây, máy tính, bàn, kệ sách, đèn, ti vi). Danh sách đồ còn thêm theo từng story.
- Hung thủ là người duy nhất cùng phòng với nạn nhân. Người chơi không chọn hung thủ; đặt đúng hết thì game tự chỉ ra.
- Mỗi case có đúng 1 lời giải, giải được chỉ bằng suy luận.
- Không kiểm tra khi đặt. Submit chỉ bấm được khi đã đặt đủ N người.
- Submit sai: mất 1 tim, màn Failed chỉ liệt kê luật bị vi phạm, không chỉ ra ô sai. Try Again quay lại ván với bàn giữ nguyên.
- Đồng hồ đếm lên, không giới hạn thời gian.

## 3. Manh mối

- Một case có nhiều câu. Một câu có thể nhắc nhiều nhân vật, một nhân vật có thể nằm trong nhiều câu. Có câu ghép 2 vế nối bằng "and".
- Số câu tối đa: Easy N, Medium N+2, Hard N+4.
- Các loại câu đã chốt:
  - C01 đứng trên sàn
  - C02 cạnh vật
  - C03 cùng phòng với vật
  - C04 cùng phòng với người
  - C05 một mình
  - C07 trong phòng
  - C08 câu của nạn nhân ("The Victim was alone with someone.")
  - C09 không ở phòng
  - C10 không cạnh vật
  - C11 cùng hàng hoặc cột với vật
  - C12 phòng trống hoặc số người trong phòng
  - C13 khác phòng
  - C14 vị trí trên bàn (góc bàn, đứng sát tường ngoài = mép bàn; tường giữa hai phòng không tính)
  - C15 câu ghép, 2 hoặc 3 vế ("A, B và C"; Hard dùng tới 3 vế)
  - C16 trên nội thất đặt lên được
  - C17, C18 ở hàng N, ở cột N (dùng cho hint, đếm từ 1)
  - C19, C20 ở / không ở góc phòng (góc của phòng, khác C14 là góc bàn)
  - C21 không đứng cạnh đồ vật nào (4 ô kề cùng phòng đều trống, thảm cũng tính là đồ)
- "Cạnh tường" là sát tường ngoài, tức C14 (nếu hiểu là tường giữa hai phòng thì có bàn Hard ra 2 lời giải).
- C06 "đứng cạnh người khác" tạm bỏ.
- Sổ manh mối gáy lò xo liệt kê mọi câu. Bấm chip thì mọi câu nhắc người đó sáng lên và sổ cuộn tới; bấm câu thì không làm gì. Câu được gạch và mờ khi mọi nhân vật nó nhắc tới đã được đặt, không xét đúng sai.

## 4. Gameplay (màn chơi)

- Thanh trên (đổi 2026-11-05, thầy góp ý, Figma S04-T): Undo, đồng hồ, số tim, Hint (ô số hint, bấm là dùng 1 hint; hết thì hiện dấu quảng cáo), bánh răng Settings. Back và How to play chuyển vào menu bánh răng.
- Menu bánh răng (S14-G): âm thanh, rung, tự đánh X, Cách chơi, Chơi lại, Trang chủ, Chơi tiếp. Mở menu thì đồng hồ dừng. Nút back của Android mở menu này.
- **Âm thanh và rung (2026-12-01):** mỗi thao tác và khoảnh khắc có tiếng riêng (22 sự kiện, ghi ở tab Hiệu ứng của sheet, FX29, FX47 đến FX50); đánh X là tiếng bút chì, 4 nét đổi ngẫu nhiên và lệch cao độ nhẹ. Nhạc nền nhỏ, tự hạ khi có tiếng thắng/thua/mở khóa (bản hiện tại chỉ giữ chỗ). Rung ngắn khi đặt người, đánh X, đi sai, thắng, thua, HARD CASE và nhận thưởng. Âm thanh và Rung là hai công tắc riêng.
- **Kéo chip (G33, 2026-11-05):** ngoài cách cũ (bấm chip rồi bấm ô), có thể kéo chip thả thẳng vào ô. Đang chọn Bút chì thì thả là ghi chú; công cụ khác thì thả là đặt người (người đã đứng chỗ khác thì dời sang). Thả ra ngoài bàn thì không làm gì; chip nạn nhân không kéo được. Kéo chỉ thêm, không gỡ: thả vào đúng chỗ người đó đang đứng, hay ghi chú đã có, thì giữ nguyên.
- Công cụ: Place, Pencil, Mark, Eraser (mặc định Place).
- Không đặt đè: ô đã có người thì phải gỡ bằng Eraser. Đặt xong không tự chuyển chip.
- Chip đầu tiên là nạn nhân.
- Auto-mark (Settings, bật sẵn): đặt người thì các ô trống cùng hàng và cột tự đánh X; gỡ người thì X tự đánh cũng mất.
- Ghi chú bút chì của người đã được đặt lên bàn thì ẩn ở các ô khác; gỡ người đó ra thì ghi chú hiện lại (2026-11-01).
- Trang chủ (trong menu bánh răng) hiện popup xác nhận. **Thoát ra Home là mất bàn**, đồng hồ và các hint đang mở; hint đã dùng không hoàn.
- **Chơi lại (G34, chốt 2026-11-05):** xóa bàn, đồng hồ về 0, giữ các hint đã mở (đã trả tiền). Bàn đã có ít nhất 1 người thì hỏi trước và mất 1 tim, như thoát (T06); bàn trống thì chơi lại ngay. Mất tim cuối thì hiện popup tim; có tim thì chơi lại, đóng popup thì về Home.
- **Giữ ván dở khi app bị đóng (đổi 2026-11-01; trước đây tắt hẳn app là mất bàn).** App chuyển nền thì bàn được lưu và đồng hồ dừng. Điện thoại hay người chơi tắt hẳn app thì lần mở sau vào thẳng case đó, bàn như cũ: người, X, ghi chú, hint đã mở, thời gian. Phá xong hoặc thoát case thì bỏ bản lưu. Bàn còn trống (chưa đặt, chưa đánh dấu, chưa mở hint) thì không lưu. Daily của ngày trước không mở lại. Đang 0 tim thì popup tim hiện trước; đóng popup là bỏ bàn, như thoát.
- **Case có tay hướng dẫn (F01, S04-G, thầy đề nghị 2026-11-16):** mở app lần đầu là vào thẳng case 1 Easy của Next Door (`nextdoor_easy_01`), 16 bước: đọc (chạm để tiếp), bấm chip, đặt người vào ô, Submit. Chỉ chỗ đang chỉ bấm được (công cụ, Undo, Hint, bánh răng, kéo chip, nút back Android đều bị chặn; tự đánh X luôn bật), nên không thể thua hay thoát. Chưa phá xong thì mỗi lần mở app chơi lại từ đầu. Phá xong thì về Home và 9 trang Tutorial (S15) hiện đè lên; nút X đóng được ở mọi trang. Sau đó Tutorial chỉ mở từ Settings.
- Solved: bàn đáp án có nhãn Murderer, bảng XP, Continue. Các popup sau Solved hiện theo thứ tự: thẻ nhân vật mới, lên rank, quà Daily, cốt truyện, story mới; quảng cáo xen giữa màn hiện sau cùng.

**Loại câu mới (chốt 2026-11-05; code, solver và máy sinh case xong 2026-11-10; chi tiết ở sheet Manh mối):** C22 ở hàng phía trên / dưới một người; C23 ở cột bên trái / phải một người; C24 có đúng N người trong phòng; C25 ở trong nhà / ngoài trời; C26 ở cùng đúng một người khác. Mỗi loại câu có 2-3 cách nói cùng nghĩa (R07). Nạn nhân tính là một người trong C24 và C26. Phòng ngoài trời: Vườn, Cầu tàu, Sân trong, Hồ bơi. Máy sinh case dùng thêm C03, C09, C11, C13. Luật máy sinh: không câu nào lấy hung thủ làm người thứ hai; câu quan hệ (khác phòng, trên/dưới, trái/phải) Easy tối đa 1, Medium tối đa 2; Medium có thể có thêm 1 câu đếm người trong phòng; Hard không nói một cặp người hai lần. Câu đếm người trong phòng (C12, C24) chỉ bị gạch khi bàn đã đủ người. Trong câu tiếng Anh, nạn nhân đứng sau động từ viết "the Victim".

**Next Door mở rộng (vẽ trên Figma 2026-11-05, vào Unity 2026-11-10):** đủ asset cho 30 Easy + 30 Medium + 30 Hard: 23 loại phòng, 53 đồ vật (5 loại sàn đứng được, 12 loại chỗ ngồi), 20 nhân vật. Story 2 Lighthouse Harbor (Bến Hải Đăng) và Story 3 Hollow Manor (Dinh Thự Vắng) chỉ có bìa, hiện "Sắp ra mắt": luôn khóa, không bán trong Shop, không có nút lọc ở bộ sưu tập. 6 hàng xóm mới và nghề trên thẻ (bản nháp, sửa được): Pip giao báo, June làm vườn, Theo huấn luyện viên, Bea tay trống, Omar thợ sửa, Wren cứu hộ. Bộ sưu tập có 19 thẻ. Next Door có đủ 30 Easy, 30 Medium, 30 Hard (2026-11-16).

## 5. Hint

- Mỗi lần bấm Hint tốn 1 hint và mở 1 câu sự thật, hiện thành chip có bóng đèn ở trên bàn. Hint không đặt người, không tô ô.
- Câu hint dùng các dạng "X was with Y", "Nobody was in the {Room}", "X was in row N", "X was in column N" (C17, C18, đếm từ 1), "X was in the {Room}".
- Danh sách hint cố định theo case (trường `Hints` trong JSON), không đổi theo bàn đang đặt, không báo ai đặt sai. Mỗi nghi phạm trừ hung thủ có 1 câu, thêm "Nobody was in…" cho phòng trống còn có ích. Không câu nào nhắc hung thủ. Thứ tự theo solver suy luận.
- Chip giữ suốt ván (cả sau Failed, Try Again); thoát case thì mất. Hint không trừ XP.
- Nguồn hint:
  - 3 hint khi cài game.
  - Quảng cáo ở popup Hết hint: 1 hint dùng ngay, không giới hạn.
  - Quảng cáo trong Shop: 2 hint, 5 lượt mỗi ngày.
  - Mỗi lần xong Daily: 2 hint.

## 6. Tim (thể lực)

- Tối đa 10. Hồi 1 tim mỗi 15 phút theo giờ thật, kể cả khi tắt app. Bắt đầu với đầy tim.
- Mất 1 tim khi Submit sai (T04), và khi thoát giữa ván lúc bàn đã có ít nhất 1 người (T06, chốt 2026-10-15; bàn trống thoát miễn phí, popup thoát báo trước). Vào case, dùng hint không tốn tim; Chơi lại giữa ván tốn tim như thoát (G34). Daily cũng mất tim như case thường.
- T07 (case đầu không mất tim) đã bỏ ngày 2026-11-16: case đầu là case có tay hướng dẫn, không nộp sai hay rời ván được, nên mọi case đều theo T04/T06.
- Tim mua hoặc nhận được thì được vượt quá 10; khi đang vượt thì không hồi.
- Hết tim: về Home, không vào được case nào (kể cả chơi lại và Daily) cho tới khi có tim. Nếu tim về 0 giữa ván, Try Again mở popup Hết tim; có tim ngay trong popup (quảng cáo +1 tim, tối đa 10 lượt mỗi ngày, hoặc mua) thì quay lại ván với bàn giữ nguyên, đóng popup thì về Home.
- Tim vô hạn: bán theo giờ, và tặng 1 giờ ở ngày thứ 7 của chuỗi Daily.

## 7. Nội dung và tiến độ

- Game chia thành story. Mỗi story có 3 độ khó, mỗi độ khó 10 case (30 case mỗi story). Ra mắt với 2 story; nội dung story chủ dự án điền sau.
- Mỗi độ khó luôn có 6 case chưa phá đang mở. Ba độ khó mở song song.
- Story mở lần lượt: phá đủ số case của story trước (mặc định 20, riêng từng story) thì mở story sau. Shop bán mở vượt story. Story exclusive mở từ nút Exclusive ở Home (popup vuốt chọn story), mua mới chơi được.
- Cốt truyện: chương 1 mở ở mốc 10 case, chương 2 ở mốc 20 case.
- Mỗi case có một câu dẫn truyện ngắn (EN/VI) để hiện trên tập hồ sơ ở Home.
- **Daily:** mỗi ngày 1 case duy nhất, giống nhau cho mọi người chơi.
  - Độ khó theo ngày: thứ Hai, thứ Ba Easy; thứ Tư đến thứ Sáu Medium; cuối tuần Hard.
  - Bảng xếp hạng chỉ có tab Everyone, xếp theo thời gian giải Daily hôm nay (nhanh hơn đứng trên). Khung đã chạy (2026-12-02): 5 dòng, dòng của người chơi tô vàng; chưa có server thì chỉ hiện thời gian của người chơi và câu "bảng online sắp ra mắt". Tài khoản và server tính sau.
  - Daily lấy từ kho làm sẵn, chọn theo ngày, nên chơi được offline.
- **Hai chuỗi riêng:**
  - Chuỗi ngày chơi: ngày phá ít nhất 1 case, chỉ hiển thị trong Stats.
  - Chuỗi Daily: mỗi ngày xong Daily +2 hint, ngày 7 thêm 1 giờ tim vô hạn, lặp lại sau ngày 7, bỏ một ngày thì về ngày 1.
- **XP mỗi case** = XP độ khó (100 / 250 / 500) + XP thời gian + 100.
  - Công thức XP thời gian: MAX(1, làm tròn(100 x (1 - thời gian / mốc))).
  - Mốc: Easy 6 phút, Medium 10 phút, Hard 15 phút.
- **Rank theo tổng XP:** Unranked 0, Rookie 500, Detective 3.000, Inspector 10.000, Chief Inspector 25.000, Legend 60.000.
- Bộ sưu tập nghi phạm: phá case thì mở thẻ nhân vật, lọc theo màu.

## 8. Kiếm tiền

- Không có coin. Mọi thứ mua bằng tiền thật.
- Gói hint: 8 / 20 / 50 / 100 / 200 / 500, giá $0.99 đến $24.99.
- Gói tim: nạp đầy $0.99, vô hạn 1 giờ $1.99, vô hạn 24 giờ $4.99.
- Story: mở vượt $2.99, exclusive $4.99. Remove ads $9.99 (tắt quảng cáo xen giữa màn và banner, quảng cáo có thưởng vẫn còn).
- Starter pack (P40): $1.99, mua một lần: 25 hint + tim vô hạn 1 giờ; đứng đầu Shop cho tới khi mua.
- Game là bài tập cuối kỳ, không lên Store: IAP vẫn dùng store offline (bấm mua là nhận), banner và bảng xếp hạng giữ khung để chứng minh đã tích hợp.
- Quảng cáo xen giữa màn: sau mỗi 2 lần submit (tính cả submit sai), chỉ bật khi người chơi đã phá đủ 5 case, hiện khi bấm Continue hoặc Try Again, cách quảng cáo trước ít nhất 60 giây.
- Banner (A05, 2026-11-17): 320x50 ở đáy màn chơi, chỉ khi màn chơi đang ở trên cùng (popup, bảng trượt, màn Solved/Failed thì ẩn); không có ở case hướng dẫn; mất khi mua Remove ads.
- SDK: quảng cáo qua Unity LevelPlay (mạng Unity Ads), analytics qua Firebase, cả hai đã cài và chạy trên máy (2026-12-02). Banner tích hợp xong nhưng Unity Ads chưa trả quảng cáo banner (No fill); chủ dự án chấp nhận, có thể bỏ banner sau vì ảnh hưởng thẩm mỹ. Cách bật và danh sách sự kiện: `Ads_Analytics_Setup.md`.
- Analytics theo kiểu bảng cân bằng level (2026-12-02): mỗi case ghi lần thử (`attempt`), phiên bản case, tiến độ bàn khi thua hoặc bỏ, số lần nộp, số gợi ý; thêm phễu hướng dẫn 16 bước, lựa chọn ở popup hết gợi ý/hết tim, mở Shop. Dùng để tìm case quá khó (thắng lần đầu thấp, bỏ giữa chừng cao) rồi sửa và so trước/sau.
- Game chỉ chơi màn hình dọc (khoá Portrait).

## 9. Bỏ khỏi bản cũ

Coin; booster Auto X, Hint cũ, Eraser, Magnifier; 3 mạng và kiểm tra ngay khi đặt; thể lực 5 hồi 3 giờ; Release / Arrest; Extra Life; danh sách 25 level; nhấn giữ ô để đặt. Giữ lại: sổ manh mối gáy lò xo, tem nhân vật (mỗi người một màu và một đặc điểm).

