# CaseDoku

> [!IMPORTANT]
> **Lưu ý trước khi xem mã nguồn: file cấu hình và key trong repo này là GIẢ ĐỊNH.**
>
> - **`Assets/google-services.json` là file giả định (placeholder).** Mọi giá trị trong đó (project id, app id, API key) đều là giá trị giả: không trỏ tới project Firebase nào và **không dùng được**. File này chỉ để thể hiện đúng cấu trúc và vị trí file mà Firebase cần trong project Unity.
> - **`Assets/_Project/Scripts/LevelPlay/LevelPlayKeys.cs` để trống key quảng cáo.** Game sẽ tự dùng quảng cáo thử.
> - **Vì sao:** đây là repo công khai. File cấu hình Firebase và key quảng cáo thật là thông tin riêng của tài khoản, nên được giữ ngoài repo. Code tích hợp và SDK vẫn có đầy đủ.
> - **Bản APK nộp kèm** được build từ bản có cấu hình và key thật, nên quảng cáo và analytics chạy thật trên bản đó.
>
> Muốn chạy với Firebase thật: tạo project Firebase riêng, tải `google-services.json` của project đó và chép đè lên file giả (xem `Docs/Ads_Analytics_Setup.md`). Không commit file thật lên repo.

Game giải đố suy luận cho điện thoại (Android, màn hình dọc), làm bằng Unity. Mỗi vụ án là một bàn cờ chia phòng. Người chơi đọc manh mối và xếp mỗi nghi phạm vào một ô, sao cho mỗi hàng và mỗi cột có đúng một người. Kẻ đứng một mình cùng nạn nhân là hung thủ. Game có hai ngôn ngữ: tiếng Anh và tiếng Việt.

## Nội dung

- **Story "Next Door"**: 90 vụ án (30 Easy 5x5, 30 Medium 6x6, 30 Hard 7x7). Hai story sau đang ở trạng thái "Sắp ra mắt".
- **Daily**: mỗi ngày một vụ, kho đủ 364 ngày. Có chuỗi ngày chơi và quà ngày thứ 7.
- **Hệ thống**:
  - Tim (hồi theo thời gian thực) và hint (mỗi lần mở một câu gợi ý).
  - XP và cấp bậc, thống kê, bộ sưu tập thẻ nghi phạm, cốt truyện theo chương.
  - Shop (store offline, có sẵn adapter Unity IAP), quảng cáo (Unity LevelPlay), analytics (Firebase).
- **Hướng dẫn**: vụ án đầu tiên có bàn tay chỉ từng bước, kèm 12 thẻ luật trong How to play.
- **Level Editor**: công cụ vẽ và kiểm tra vụ án, chạy ngay trong Unity.

## Yêu cầu

- **Unity 6000.3.7f1** (Unity 6.3), có module Android Build Support.
- **.NET SDK 8 trở lên** nếu muốn chạy test và các công cụ dòng lệnh (không bắt buộc để mở game).
- **Python 3 + Pillow** nếu muốn sinh lại sprite từ `ArtSource` (không bắt buộc).

## Mở và chạy

1. Mở thư mục này bằng Unity Hub, chọn Unity 6000.3.7f1. Lần đầu mở, Unity sẽ import và tải package (UniTask được lấy từ GitHub).
2. Mở scene `Assets/_Project/Scenes/Main.unity`, rồi bấm Play. Nên đặt Game view theo khung dọc, ví dụ 1080x1920 hoặc 1264x2780.
3. Cạnh nút Play có hai nút. **New player** chơi như máy mới cài: vào vụ án có hướng dẫn, và trả lại save của bạn khi dừng. **My save** chơi bằng save hiện có. Hai nút này cũng nằm trong menu **CaseDoku > Play**.
4. Khi đang Play, menu **CaseDoku > Debug** có các lệnh: đổi ngôn ngữ, đặt tim, tua đồng hồ, thắng ngay (F9), thua ngay (F10).

Prefab và scene đều do code sinh ra. Muốn đổi giao diện thì sửa builder trong `Scripts/Editor/Build`, rồi chạy **CaseDoku > Build Scene**.

## Build APK

Chạy **CaseDoku > Build > Android APK**. File ra nằm ở `Builds/Android/`. Package là `com.buggycats.casedoku`, ký bằng debug keystore.

**Tải APK có sẵn:** [CaseDoku_20261215_1019.apk](https://github.com/tan-titz/CaseDoku_TanBH/releases/download/v2026.12.15/CaseDoku_20261215_1019.apk) (bản 15/12/2026, xem mục [Releases](https://github.com/tan-titz/CaseDoku_TanBH/releases)). Bản này build từ dự án gốc có cấu hình và key thật.

## Quảng cáo và analytics trong repo này

Mã nguồn công khai **không chứa key**. Code tích hợp và SDK vẫn có đủ, nên game vẫn chạy bình thường:

- **Quảng cáo**: `Assets/_Project/Scripts/LevelPlay/LevelPlayKeys.cs` để trống. Khi chưa có key, game hiện quảng cáo thử (popup đếm ngược, banner xám), kể cả trên điện thoại.
- **Analytics**: `Assets/google-services.json` là file giả định (xem lưu ý đầu trang). Trong Editor, sự kiện được in ra Console. Trên máy, cấu hình giả không trỏ tới project Firebase nào, nên không có sự kiện nào được gửi đi.

Muốn bật quảng cáo thật và analytics, xem `Docs/Ads_Analytics_Setup.md`. Bản APK nộp kèm được build với key thật.

## Cấu trúc thư mục

| Thư mục | Nội dung |
|---|---|
| `Assets/_Project/Scripts/Core` | Luật chơi và dữ liệu, C# thuần, không dùng UnityEngine: bàn, manh mối, solver suy luận, hint, kiểm tra case, save, tim, Daily, Shop, quảng cáo, analytics |
| `Assets/_Project/Scripts/UI` | Khung UI chung: UIManager, window, theme, hiệu ứng, âm thanh, rung |
| `Assets/_Project/Scripts/Game` | Các màn hình: màn chơi, menu, popup, khởi động (`AppRoot`) |
| `Assets/_Project/Scripts/{LevelPlay, Firebase, UnityIap, AdsKit}` | Adapter cho SDK. Mỗi adapter chỉ biên dịch khi package tương ứng đã được cài |
| `Assets/_Project/Scripts/Editor` | Dựng scene, prefab, skin, build APK |
| `Assets/_Project/Dev` | Đồ dùng cho phát triển, chỉ chạy trong Editor và không vào bản build: Level Editor, máy sinh case (LevelGen), menu Play/Debug |
| `Assets/_Project/Data` | Vụ án (`Cases/`, `Daily/`), `Stories.json`, bảng chữ EN/VI `Strings.csv` |
| `Assets/_Project/{Art, Audio}` | Sprite, font, âm thanh (nguồn gốc ghi ở `Audio/SOURCES.md`) |
| `ArtSource` | Nguồn art: atlas xuất từ Figma, ảnh đồ vật và bìa đã sinh, font, icon app, script Python sinh sprite (`tools/export_unity_art.py`) |
| `Tools/CoreTests` | Test xUnit cho Core, LevelGen và Level Editor (666 test) |
| `Tools/CaseCheck` | Kiểm tra mọi file case: đúng một lời giải, giải được bằng suy luận, hint hợp lệ |
| `Tools/LevelGen` | Sinh case từ dòng lệnh |
| `Docs` | Tài liệu thiết kế và kỹ thuật (tiếng Việt) |

Phụ thuộc giữa các assembly đi một chiều: `Game -> UI -> Core`. Core không biết gì về Unity, nên test và công cụ chạy được bằng `dotnet`.

## Test và công cụ

```
dotnet test Tools/CoreTests                               # 666 test
dotnet run --project Tools/CaseCheck                      # kiểm tra mọi case trong Data/Cases
dotnet run -c Release --project Tools/LevelGen -- -d Easy -n 5 --dry   # sinh thử 5 case Easy (in ra, không ghi file)
```

## Level Editor

Chạy **CaseDoku > Level Editor > Run in Unity**, rồi đặt Game view 1920x1080. Trên bàn, bạn tô phòng, đặt đồ vật và người. Mỗi manh mối sửa bằng chip. Panel CHECK báo số lời giải và độ sâu suy luận. Nút Suggest gợi ý bộ manh mối.

Khi bấm Save:
- Case có đúng một lời giải được lưu vào `Data/Cases`.
- Case chưa đạt được lưu vào `Dev/Drafts`, và game không đọc thư mục này.

Nút **Play in Unity** chơi thử case đang mở trên một bản sao save. Thêm case mới xong thì chạy **CaseDoku > Build Scene** để đưa vào game.

## Tài liệu

- `Docs/Game_Design.md`: luật chơi, manh mối, tim, hint, Daily, kinh tế.
- `Docs/Architecture.md`: các assembly, vai trò từng file, định dạng dữ liệu, cách sinh case.
- `Docs/UI_Design.md`, `Docs/Art_Style.md`: danh sách màn hình, style "Paper Dossier", quy trình asset.
- `Docs/Ads_Analytics_Setup.md`: cách cài quảng cáo và Firebase, danh sách sự kiện analytics.

## Thư viện bên thứ ba

DOTween (Demigiant), UniTask (Cysharp), Unity Addressables, Input System, TextMeshPro, URP, Unity LevelPlay, Firebase Analytics. Font chữ là Google Fonts (Zilla Slab, Roboto Slab, Alfa Slab One, Courier Prime, IBM Plex Mono). Nguồn âm thanh ghi ở `Assets/_Project/Audio/SOURCES.md`.
