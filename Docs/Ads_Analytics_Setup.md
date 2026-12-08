# CaseDoku: cài quảng cáo (LevelPlay + Unity Ads) và Firebase Analytics

Phần code đã làm sẵn. Bạn chỉ cần đăng ký tài khoản, cài 2 SDK, rồi điền key vào **đúng 1 file**. Chưa điền key thì game vẫn chạy bình thường bằng quảng cáo thử, kể cả trên điện thoại.

> **Trạng thái trong repo này:** LevelPlay 9.7.0 + Unity Ads và Firebase Analytics 14.1.0 (`Packages/*.tgz`) đã cài sẵn, nhưng **key đã được gỡ khỏi mã nguồn công khai**: `LevelPlayKeys.cs` để trống (game dùng quảng cáo thử) và không có `google-services.json`. Muốn có quảng cáo thật và analytics thì điền key của bạn theo mục 2.4 và mục 3. Bản APK nộp kèm được build với key thật: Interstitial và Rewarded chạy; banner `No fill` dù cấu hình đúng.

---

## 0. Code đã có (không cần sửa)

| Phần | File | Ghi chú |
|---|---|---|
| Luật quảng cáo | `Scripts/Core/App/Ads.cs` | Giới hạn mỗi ngày, phần thưởng, luật Inter, luật banner, Remove ads |
| Adapter LevelPlay | `Scripts/LevelPlay/LevelPlayAdService.cs` | Chỉ biên dịch khi đã cài package **Ads Mediation**. Tự load, tự load lại khi lỗi (chờ 2, 4, 8 ... 64 giây), nhận thưởng cả khi Android báo thưởng sau lúc đóng quảng cáo |
| **Key LevelPlay** | **`Scripts/LevelPlay/LevelPlayKeys.cs`** | **File duy nhất bạn phải sửa** |
| Banner trên màn chơi | `Scripts/Game/GameScreenWindow.Banner.cs`, `Game/App/BannerArea.cs` | Màn chơi chừa sẵn một dải ở đáy cho banner, nút NỘP nằm phía trên dải này |
| Banner thử trong Editor | `Scripts/Game/App/TestBanner.cs` | Dải xám "TEST BANNER 320x50" |
| Sự kiện analytics | `Scripts/Core/App/Analytics.cs` (`GameEvents`) | Trong Editor, sự kiện được in ra Console dạng `[Analytics] ...` |
| Adapter Firebase | `Scripts/Firebase/FirebaseAnalyticsSink.cs` | Chỉ biên dịch khi đã cài Firebase Analytics. `Editor/FirebaseDefine.cs` tự bật define `CASEDOKU_FIREBASE` khi phát hiện SDK |

### Luật quảng cáo đang dùng

| Loại | Khi nào | Luật |
|---|---|---|
| **Banner** | Trên màn chơi (S04) | Chỉ hiện khi màn chơi nằm trên cùng: mở popup, sheet hint/tim, màn Solved/Failed hay quảng cáo toàn màn hình thì banner ẩn. Không hiện ở case hướng dẫn đầu tiên. Mua Remove ads thì mất hẳn |
| **Inter** | Sau Submit: bấm Continue ở Solved hoặc Try Again ở Failed | Từ case thứ 5 trở đi; cứ 2 lần Submit một lần; **cách lần quảng cáo trước ít nhất 60 giây**; tắt khi đã mua Remove ads |
| **Reward** | Popup hết hint: +1 hint, không giới hạn<br>Shop: +2 hint, 5 lần/ngày<br>Popup tim: +1 tim, 10 lần/ngày | Chỉ thưởng khi xem hết; vẫn có khi đã mua Remove ads |

Các con số nằm ở `AdRules` trong `Ads.cs` (khớp với Sheet, tab Kiếm tiền). Trên dashboard LevelPlay **không cần** đặt capping hay pacing, vì game đã tự giữ luật.

---

## 1. Việc cần quyết trước: package name Android

Package name đã chốt là **`com.buggycats.casedoku`** (Company `BuggyCats`, Product `CaseDoku`). Firebase và Google Play gắn chặt với package name, nên **không đổi nữa**. Chỗ đặt: **Project Settings → Player → Android → Other Settings → Package Name** (tick Override Default Package Name). Đổi Company hoặc Product thì save trong Editor chuyển sang thư mục khác (`AppData/LocalLow/<Company>/<Product>`), nhớ chép save cũ sang.

---

## 2. LevelPlay + Unity Ads

### 2.1. Cài package (trong Unity)

1. **Window → Package Manager → Unity Registry**, tìm **Ads Mediation** (`com.unity.services.levelplay`), bấm **Install**. Code đã được biên dịch thử với bản **9.6.0**.
   - **Không cần** import Sample, vì code của sample đã có sẵn trong `LevelPlayAdService.cs`.
   - Nếu được hỏi cài **Mobile Dependency Resolver (EDM4U)** thì đồng ý. Nếu Unity hỏi bật **Custom Main Gradle Template** hoặc **Custom Gradle Properties Template** thì cũng đồng ý.
2. **Ads Mediation → Network Manager**: cài **Unity Ads**. Sau bước này phải có thư mục `Assets/LevelPlay/Editor/`. Thiếu bước này thì trên điện thoại sẽ không có quảng cáo Unity Ads.
3. **Assets → External Dependency Manager → Android Resolver → Force Resolve.**
4. **Không bật** Ads trong **Project Settings → Services**. Đó là Unity Ads kiểu cũ, sẽ xung đột với LevelPlay.

### 2.2. Unity Dashboard ([cloud.unity.com](https://cloud.unity.com))

1. Liên kết dự án: **Edit → Project Settings → Services**, chọn Organization của bạn, **Create project ID** (hoặc Link với project đã có).
2. **Monetization → Get started**. Khi được hỏi mediation thì chọn **Unity LevelPlay**.
3. **Monetization → Apps → Add app**: tên `CaseDoku`, Platform **Android**, chưa lên store. **Chỉ bấm tạo một lần**, vì app trên Unity Dashboard không xoá được.
4. Ghi lại các thông tin sau:

| Thông tin | Lấy ở đâu |
|---|---|
| **Game ID** (Android) | Monetization → Apps / Placements, dưới tên app |
| **Placement ID** | Monetization → Placements: `BP_Banner_Android`, `BP_Interstitial_Android`, `BP_Rewarded_Android` (Unity tạo sẵn) |
| **API Key** | Monetization → Settings → API management → Monetization Stats API Access |
| **Organization Core ID** | Administration → Organization settings → dòng **Organization ID** (dạng số) |

### 2.3. LevelPlay ([platform.ironsrc.com](https://platform.ironsrc.com))

1. **Apps → Add app**: Not live yet; tên `CaseDoku`; Android; COPPA **Not directed** (game không nhắm trẻ em). Bấm **Save and set up ad units**.
2. **Setup → Ad units → Create** đủ 3 unit:

| Tên | Định dạng | Ghi chú |
|---|---|---|
| `banner` | Banner | Refresh 25-30 giây |
| `interstitial` | Interstitial | |
| `rewarded` | Rewarded | Tên và số lượng reward bất kỳ: phần thưởng thật do game quyết định |

3. **Setup → Networks → Unity Ads**: điền **API Key** và **Organization Core ID**, **tắt Bidder auto-setup**, rồi Save.
4. **Setup → Instances → CaseDoku → Unity Ads (Bidding)**: điền **Game ID**. Ở mỗi tab (Rewarded, Interstitial, Banner) bấm **+ Add instance**, chọn placement `BP_…_Android` tương ứng, Mediation groups **All Countries**, rồi Save. Phải dán đúng chuỗi `BP_…`, không dán mã app.
5. **Setup → Test devices**: thêm điện thoại test (Advertising ID của máy).

### 2.4. Điền key

Mở **`Assets/_Project/Scripts/LevelPlay/LevelPlayKeys.cs`** và điền 4 dòng:

```csharp
public static readonly string AndroidAppKey = "";          // App Key (cũng là đoạn mã trên thanh địa chỉ)
public static readonly string AndroidBannerId = "";        // Ad unit ID của unit banner
public static readonly string AndroidInterstitialId = "";  // Ad unit ID của unit interstitial
public static readonly string AndroidRewardedId = "";      // Ad unit ID của unit rewarded
```

- `ValidateIntegration = true`: lúc khởi động, LevelPlay kiểm tra adapter và in kết quả vào `adb logcat`. Hợp lúc đang cài đặt; nhớ tắt khi phát hành.
- `UseInEditor = true`: Editor dùng quảng cáo giả của LevelPlay thay cho quảng cáo thử của CaseDoku. Mặc định để `false`.

---

## 3. Firebase Analytics

1. [console.firebase.google.com](https://console.firebase.google.com): **Add project** (bật Google Analytics), rồi **Add app → Android** với package name ở mục 1.
2. Tải **`google-services.json`** về, đặt vào **`Assets/`** (ví dụ `Assets/google-services.json`).
3. Cài SDK **Firebase Analytics**. Chỉ cần gói Analytics. **Dự án này đã làm theo cách tarball**, và file `com.google.firebase.app` đã được đóng gói lại: bỏ phụ thuộc `com.google.external-dependency-manager` (LevelPlay đã mang EDM4U của Unity, hai bản cùng lúc sẽ trùng) và bỏ thư viện Editor macOS/Linux. Unity 6.3 hỏi "Missing Signature" khi cài tgz: bấm cho tiếp tục. Hai cách:
   - **.unitypackage:** tải Firebase Unity SDK, giải nén, rồi **Assets → Import Package → Custom Package → `FirebaseAnalytics.unitypackage`** (cách phổ biến).
   - **Package Manager:** tải `com.google.firebase.app-14.1.0.tgz` và `com.google.firebase.analytics-14.1.0.tgz` (từ trang "Unity SDK archives" của Firebase), chép vào thư mục `Packages/`, rồi **Add package from tarball** (cài app trước, analytics sau).
4. Unity biên dịch lại, Console in dòng `[CaseDoku] Firebase Analytics found: CASEDOKU_FIREBASE added to ...`. Từ lúc đó adapter Firebase được bật.
5. **Assets → External Dependency Manager → Android Resolver → Force Resolve.**
6. Không có key nào phải điền vào code: Firebase đọc mọi thứ từ `google-services.json`.

> Nếu sau này gỡ Firebase mà build báo lỗi trong `CaseDoku.Firebase`, xoá `CASEDOKU_FIREBASE` trong **Project Settings → Player → Scripting Define Symbols**.

### Các sự kiện được gửi

| Sự kiện | Khi nào | Tham số |
|---|---|---|
| `level_start` | Mở một case | `level_name` (id case), `level_version` (8 ký tự, đổi khi sửa case), `story`, `difficulty`, `daily` (1 nếu là Daily), `attempt` (lần bắt đầu mới thứ mấy của người này ở case này), `resumed` (mở lại ván dở, cùng attempt) |
| `level_end` | Mỗi lần Submit | như trên, cộng `success` (1/0), `seconds`, `hints_used`, `submit` (lần nộp thứ mấy trong attempt), `progress` (0-100, % người đã xếp), `wrong` (số lỗi khi nộp sai) |
| `level_quit` | Rời case từ menu bánh răng, hoặc Chơi lại (Replay gửi quit rồi `level_start` với attempt mới) | case, `seconds`, `hints_used`, `submits`, `progress` |
| `tutorial_begin` / `tutorial_complete` | Bắt đầu / giải xong case hướng dẫn | |
| `tutorial_step` | Mỗi bước của case hướng dẫn hiện ra | `step` (1-16), `steps` |
| `hint_used` | Mở 1 gợi ý | case, `hint_index` |
| `out_of_hints` | Popup hết gợi ý đóng | `choice`: `ad` / `buy` / `close` |
| `out_of_hearts` | Popup tim đóng (chỉ khi mở lúc hết tim) | `choice`: `ad` / `buy` / `close` |
| `shop_open` | Mở tab Shop | |
| `ad_rewarded` | Xem xong hoặc đóng một quảng cáo Reward | `placement` (`hint_popup`, `shop_hints`, `hearts`), `result` (`rewarded` / `closed` / `failed`) |
| `ad_interstitial` | Một quảng cáo Inter đã chạy | `placement`, `result` |
| `ad_impression` | Mỗi lần quảng cáo hiển thị (doanh thu, do LevelPlay báo) | `ad_platform`, `ad_source`, `ad_format`, `ad_unit_name`, `value`, `currency` = USD |
| `purchase_granted` | Mua IAP thành công và đã trao hàng | `product_id` |

Ngoài ra Firebase tự thu `first_open`, `session_start`, `screen_view`, `user_engagement` và `in_app_purchase`.

**User property** (gắn vào mọi sự kiện sau đó, để lọc báo cáo): `solved_total` (số case đã giải, story + Daily), `no_ads` (1 nếu đã mua Remove ads).

**Đọc ra các chỉ số của bảng cân bằng level** (GA4 → Explore, lọc theo `level_name` và `level_version`): Play = số `level_start` có `attempt=1`; Win Rate = `level_end success=1` / người chơi; First Try Win = `success=1` với `attempt=1` và `submit=1`; thắng không gợi ý = `hints_used=0`; Quit Rate = `level_quit` / `level_start`; thua ở tiến độ nào = phân bố `progress` của `level_end success=0` và `level_quit`; Thử ≥3 = `attempt>=3`; Drop = case cuối cùng một người mở trước khi không quay lại. Muốn dùng tham số trong báo cáo phải khai báo **custom dimension** (Admin → Custom definitions): event-scoped `level_name`, `level_version`, `difficulty`, `attempt`, `submit`, `progress`, `wrong`, `choice`, `step`, `placement`, `result`; user-scoped `solved_total`, `no_ads`. Bản miễn phí cho 50 custom dimension, chỉ tính dữ liệu từ lúc khai báo.

Muốn xem sự kiện gần như tức thì: bật DebugView trên máy test bằng
`adb shell setprop debug.firebase.analytics.app com.buggycats.casedoku`, mở lại game, rồi mở **Firebase → Analytics → DebugView** và chọn máy ở **Debug devices**.

---

## 4. Kiểm tra

**Trong Editor** (chưa cần key):
- Mở một case: có dải xám **TEST BANNER** ở đáy, nút NỘP nằm phía trên dải đó. Mở menu bánh răng thì banner ẩn.
- Console có các dòng `[Analytics] level_start ...`, `level_end ...`, `ad_interstitial ...`.
- Muốn thấy Inter trong Editor ngay: trong Play mode chọn **CaseDoku → Debug → Ads: Interstitial on next Continue**, rồi Submit và bấm Continue hoặc Try Again.
- Save đang sở hữu **Remove ads** thì sẽ không có banner và Inter, đúng luật.

**Trên điện thoại** (sau khi điền key, build APK bằng **CaseDoku → Build → Android APK**):
- `adb logcat -s Unity` phải có `[CaseDoku] LevelPlay ready` và `[CaseDoku] Firebase ready`.
- Nếu có `LevelPlayKeys.AppKey is empty: using test ads` thì key chưa được điền.
- Nếu có `LevelPlay ... did not load ...` lặp lại: app mới tạo thường cần vài giờ mới có quảng cáo. Kiểm tra lại instance `BP_…`, Test devices và Game ID.

---

## 5. Lỗi hay gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Không thấy project trên Unity Dashboard | Project chưa liên kết với Organization của bạn (mục 2.2, bước 1) |
| Bidder auto-setup báo lỗi | Tắt auto-setup, cấu hình instance bằng tay (2.3, bước 4) |
| Instance không chạy | Placement phải là `BP_…_Android`, không phải mã app |
| Build lỗi trùng thư viện (duplicate class) | Chạy **Force Resolve**; xoá các AAR cũ trùng tên trong `Assets/Plugins/Android` |
| Editor không có banner | Save đang có Remove ads; hoặc đang ở case hướng dẫn |
| Có cả AdsKit lẫn LevelPlay | Chỉ cài một trong hai: adapter nào đăng ký sau sẽ được dùng |
| Banner `Mediation No fill` mãi, log không có `Load invoked for placement: BP_Banner_Android` | Kiểm tra instance Banner trên LevelPlay; nếu đúng hết thì do Unity Ads chưa trả banner cho app mới (dự án này gặp, chấp nhận) |
| Lần load đầu `Request timed out` | Bình thường, game tự thử lại sau 2 giây |
| `adb install` báo `INSTALL_FAILED_USER_RESTRICTED` | Điện thoại (Meizu, Xiaomi...) chặn cài qua cáp: bật **Install via USB** trong Tuỳ chọn nhà phát triển, hoặc chép APK sang máy rồi cài tay |
| Cài tgz thì Unity treo, MCP mất kết nối | Hộp thoại "Missing Signature" đang chờ bấm |
| Game xoay ngang khi bật tự xoay | Player Settings → Orientation phải là Portrait (đã sửa 2026-12-02) |
