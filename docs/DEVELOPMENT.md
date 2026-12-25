# Pluton Shield: tài liệu cho người phát triển

> Tài liệu kỹ thuật (tiếng Việt): cách hoạt động, build, phát hành, giới hạn và những gì đã kiểm tra. README cho người dùng nằm ở [../README.md](../README.md).

Ứng dụng Windows chặn quảng cáo và theo dõi, kiểu AdGuard, xây trên hai repo:

- [`plutonlabs/neat-adblock`](https://github.com/plutonlabs/neat-adblock) — engine lọc (`neat_adblock.dll`, Rust, bọc adblock-rust).
- [`plutonlabs/neat-filters`](https://github.com/plutonlabs/neat-filters) — bộ luật lọc, phát hành tự động trên GitHub Releases.

> **Trạng thái:** v0.3. Lõi (`PlutonShield.Core`, gồm cả proxy) đã được chạy trên Linux với **engine thật, bộ lọc neat-filters thật, thư viện Titanium.Web.Proxy thật và Chromium thật** (xem `tests/e2e`). **Ứng dụng WinUI, phần registry/DPAPI/cài chứng chỉ vào kho Windows và khay hệ thống chưa từng được biên dịch hay chạy** (môi trường viết code không có Windows), hãy coi chúng là code chưa kiểm thử. Xem mục “Đã kiểm tra gì”.

## Cách hoạt động

```
Trình duyệt / ứng dụng ──► proxy HTTP(S) cục bộ 127.0.0.1:8877 ──► Internet
                              │  (Titanium.Web.Proxy, chứng chỉ gốc riêng của máy này)
                              ▼
                         neat_adblock.dll  (neat_check_request, neat_cosmetic_resources, ...)
```

1. Bật bảo vệ → Pluton Shield mở proxy trên 127.0.0.1 và đặt nó làm proxy hệ thống của Windows (người dùng hiện tại). Cài đặt proxy cũ của bạn được lưu lại và **trả lại** khi tắt/thoát, và cả khi khởi động lại sau sự cố.
2. Với HTTPS, Pluton Shield giải mã bằng chứng chỉ gốc tạo trên chính máy này (khóa riêng được bảo vệ bằng DPAPI, không rời máy). Ngân hàng/đăng nhập Microsoft và các tên miền bạn loại trừ được cho đi thẳng, không giải mã.
3. Mỗi yêu cầu được engine kiểm tra: cho qua, chặn (trả phản hồi trống phù hợp loại: ảnh 1×1, script/CSS rỗng, 204…), hoặc thay bằng tài nguyên vô hại (luật `$redirect`). Tham số theo dõi (`$removeparam`) được bỏ khỏi URL.
4. Trang HTML được chèn CSS ẩn phần tử, script (scriptlet) của engine và một script nhỏ của Pluton Shield (`runtime.js`), kèm nonce vào Content-Security-Policy để trang không chặn chúng. Script này lo hai việc CSS không làm được:
   - **Luật ẩn dạng thủ tục** (`:has-text(...)`, `:upward(...)`, `:matches-path(...)`, `:matches-attr(...)`, `:remove()`, `:remove-attr(...)`): chạy phía trang, theo dõi thay đổi DOM (có giới hạn tần suất).
   - **Ẩn phần tử chung theo class/id**: script gom các class/id đang có trong trang, hỏi proxy (địa chỉ nội bộ `plutonshield.invalid`, do proxy tự trả lời, không ra Internet) danh sách selector chung tương ứng từ engine (`neat_hidden_class_id_selectors`) rồi ẩn chúng.
   Luật chỉ cần CSS (kể cả `:style(...)`) vẫn được đổ thẳng vào CSS, không cần script.
5. **Bộ lọc tùy chọn của bạn** (trang “Bộ lọc của tôi”) được ghép thành một danh sách `custom.txt` (không tin cậy: không được dùng luật script-injection quyền cao) cạnh bản phát hành, trong một thư mục ghép bằng hard link; bản phát hành không bị sửa. Lưu là áp dụng ngay, không cần tải lại.
6. Bộ lọc tự cập nhật từ `neat-filters` (mặc định mỗi 6 giờ): chỉ tải tệp đổi (theo SHA-256), kiểm tra kích thước + hash, xây xong mới thay thế; engine được nạp lại không làm gián đoạn duyệt web.

## Giao diện

Trang chủ (công tắc lớn “Bảo vệ đang bật”, số liệu, nút **Kiểm tra bảo vệ**), Bộ lọc (phiên bản, cập nhật ngay), **Danh sách chặn** (bật/tắt từng danh sách của neat-filters, xếp theo nhóm: quảng cáo, theo dõi, mã độc, phiền toái, sửa lỗi, theo quốc gia, hệ thống; có ô tìm kiếm), **Ứng dụng** (các chương trình đã kết nối qua Pluton Shield, mỗi cái một công tắc “Đang lọc / Bỏ qua”; xem mục riêng bên dưới), **Bộ lọc của tôi** (soạn luật riêng, ô **Thử một địa chỉ** để xem luật sẽ chặn hay cho qua), Thống kê (tên miền bị chặn nhiều nhất, **nhật ký lọc** 100 dòng chỉ nằm trong bộ nhớ, mỗi dòng cho phép được tên miền (`AllowedHosts`) hoặc cả trang (`AllowedSites`), xem `Proxy/AllowList.cs`), **Giới thiệu** (nằm ngay trên Cài đặt: The Pluton Company và các liên kết), Cài đặt (**phiên bản, nút Kiểm tra cập nhật và nút mở dự án trên GitHub** ngay dưới tiêu đề, ngôn ngữ, cổng, chặn popup, ẩn phần tử, HTTPS, loại trừ, tự khởi động, chứng chỉ, khắc phục sự cố: “trả lại proxy Windows”, **sao chép báo cáo chẩn đoán**, mở thư mục nhật ký) và biểu tượng khay hệ thống (mở, bật/tắt, cập nhật, thoát). Đóng cửa sổ chỉ thu nhỏ vào khay. **Cài đặt lưu ngay khi bạn đổi** (không có nút Lưu); nút **Khởi động lại Pluton Shield** đóng và mở lại app (bảo vệ tự bật lại).

**Kiểm tra bảo vệ** hỏi như một trình duyệt sẽ hỏi, nhưng không cần trình duyệt: đã nạp bộ lọc chưa, proxy có trả lời không, một kết nối HTTPS qua Pluton Shield có mở được không (chứng minh Windows tin chứng chỉ Pluton Shield), luật có chặn các địa chỉ quảng cáo nổi tiếng không, Windows có đang gửi lưu lượng tới Pluton Shield không. Không gửi gì ra Internet. **Báo cáo chẩn đoán** (phiên bản, trạng thái, chứng chỉ, cài đặt, 40 dòng nhật ký cuối) không chứa mật khẩu, luật riêng hay danh sách loại trừ (chỉ số lượng); đính kèm khi báo lỗi.

**Chặn nội dung người lớn** (trang Danh sách chặn, thẻ ở đầu trang; mặc định **tắt**): xem mục riêng bên dưới.

**Ngôn ngữ:** tiếng Việt và tiếng Anh (Cài đặt → Ngôn ngữ; mặc định theo ngôn ngữ giao diện Windows: tiếng Việt thì dùng tiếng Việt, còn lại tiếng Anh). Đổi là có hiệu lực ngay, kể cả menu khay và các trang “Đã bị chặn / Đã chặn popup” do proxy trả về. Mọi chữ nằm ở `src/PlutonShield.App/Loc.cs` (khóa → (vi, en)); thêm ngôn ngữ mới = thêm một phần tử vào mỗi dòng. Thông báo lỗi từ `PlutonShield.Core` (ví dụ lỗi chứng chỉ) vẫn là tiếng Anh.

**Bộ lọc của tôi** dùng cú pháp Adblock Plus / uBlock Origin, mỗi dòng một luật, `!` là ghi chú, dòng sai bị bỏ qua (không báo lỗi):

```
||ads.example.com^                      chặn một tên miền
example.com##.banner                    ẩn phần tử trên example.com
example.com##div:has-text(Sponsored)    ẩn khối chứa chữ “Sponsored”
@@||example.org^$document               không lọc trang này
```

## Chặn nội dung người lớn

Công tắc “Chặn nội dung người lớn” (`AppSettings.AdultFilter`, mặc định tắt, **không có mật khẩu**) và công tắc con “Giữ SafeSearch luôn bật” (`ForceSafeSearch`, mặc định bật, chỉ có tác dụng khi công tắc chính bật). Chỉ có **một** danh sách: HaGeZi NSFW.

**Danh sách đi theo gói tùy chọn của neat-filters, không nằm trong `manifest.json`.** Nếu thêm vào manifest thì mọi bản app cũ sẽ tự bật nó (app cũ bật mọi danh sách trong manifest). Mỗi bản phát hành neat-filters có thêm `optional.json` (`schema` 1, `packs[]` gồm `id` `adult`, `kind` `domains`, `file` `optional-adult.txt`, `sha256`, `size`, `domains`, `source`, `license`) và tệp `optional-adult.txt` (tên miền viết thường, mỗi dòng một tên, đã sắp xếp). Dựng bằng `scripts/optional.mjs` trong `neat-filters` (nếu nguồn lỗi hoặc co lại hơn một nửa thì giữ bản cũ). Bản phát hành chưa có `optional.json` thì công tắc báo “chưa lấy được danh sách”, app thử lại mỗi 10 phút và **không chặn gì**.

**Phía app** (`PlutonShield.Core/Adult`, `Proxy/SafeSearch.cs`):

- `AdultBlocklist` tải danh sách **chỉ khi công tắc bật** (https, `optional.json` → kiểm tra id/kind/tên tệp an toàn/sha256/kích thước ≤ 30 MB/số tên miền → tải có kiểm tra sha256 vào tệp tạm → đổi tên nguyên tử → ghi `adult.json`). Tệp lưu ở `%LOCALAPPDATA%\PlutonShield\adult`, nạp lại khi khởi động sau khi kiểm tra lại sha256 (tệp bị sửa thì bị từ chối và tải lại). Tắt công tắc thì giải phóng bộ nhớ, giữ tệp. Cập nhật lỗi thì danh sách đang dùng vẫn chạy (cửa sổ hiện “lần cập nhật gần nhất lỗi”).
- Khớp **trong app**, không đưa vào engine Rust: một `HashSet`, đi từ tên miền lên cha (`a.b.example` → `b.example`, không bao giờ khớp riêng đuôi `.com`), bỏ qua địa chỉ IP. Nhờ vậy phân biệt được “nội dung người lớn” với quảng cáo (trang riêng, đúng lời) và không phải nạp lại engine.
- `ProxyService`: yêu cầu tới tên miền trong danh sách (và không nằm trong “Sites that are never filtered”) bị trả `403` + `PageText.AdultBlockedPage` (chỉ hiện **tên miền**, không hiện cả địa chỉ), loại khác (ảnh, script…) trả phản hồi trống như mọi yêu cầu bị chặn. Việc này làm **trước** engine nên chạy cả khi engine chưa nạp. HTTPS cần giải mã để trả trang; nếu không giải mã được (tắt “lọc HTTPS”), `OnTunnelConnect` đặt `DenyConnect` và trình duyệt báo lỗi kết nối.
- **SafeSearch** viết lại yêu cầu (chỉ khi giải mã được HTTPS, hoặc HTTP thường): Google `safe=active` trên `/search` (mọi tên miền `google.xx`), Bing `adlt=strict` trên `/search`, `/images/search`, `/videos/search`, `/news/search`, DuckDuckGo `kp=1` (khi có `q`), YouTube thêm header `YouTube-Restrict: Moderate`. Tham số cũ (`safe=off`, bản trùng) bị thay, tham số khác giữ nguyên. Đây là cách “best effort”: nó phụ thuộc cách từng máy tìm kiếm hiểu các tham số này.
- `ShieldRuntime.ApplyAdultSetting` bật/tắt theo cài đặt (chống lật liên tục), cập nhật cùng lúc với bộ lọc và thử lại mỗi 10 phút khi chưa có danh sách; chẩn đoán có dòng “Adult filter” và “SafeSearch”.

**Giới hạn:** dựa trên danh sách (trang mới/không có trong danh sách lọt qua); VPN, Tor, trình duyệt cấu hình bỏ qua proxy Windows, hoặc tài khoản Windows khác không bị chặn (proxy đặt theo từng người dùng); thống kê vẫn ghi tên miền bị chặn (chỉ trên máy); SafeSearch chỉ áp dụng cho các địa chỉ liệt kê ở trên (không phải mọi cách truy cập Google/YouTube, ví dụ ứng dụng không đi qua proxy).

## Chương trình được bỏ qua (trang Ứng dụng)

Mỗi chương trình đi qua proxy có một công tắc. Tắt công tắc thì Pluton Shield **bỏ qua hoàn toàn** chương trình đó (không giải mã HTTPS, không chặn quảng cáo hay trang người lớn, không áp SafeSearch); các chương trình khác vẫn được lọc như cũ. Dùng khi một chương trình lỗi hoặc không chịu kết nối vì bộ lọc (ví dụ ứng dụng ghim chứng chỉ) mà người dùng không muốn tắt cả bảo vệ. Cài đặt: `AppSettings.SkippedApps` (danh sách `SkippedApp { Exe, Path }`, mặc định rỗng, tối đa 500, `Normalize` bỏ tên không hợp lệ/trùng và sắp xếp).

**Cách nhận ra chương trình** (`PlutonShield.Core/Proxy/ClientApps.cs`):

- Titanium cho biết **PID** của chương trình đang kết nối tới proxy (`HttpWebClient.ProcessId`; trên Windows tra bảng TCP bằng `GetExtendedTcpTable`, trên Linux đọc `/proc`). `ClientAppResolver` đổi PID thành đường dẫn tệp (`Process.GetProcessById(pid).MainModule.FileName`; trên Linux đọc liên kết `/proc/<pid>/exe`) và nhớ kết quả **60 giây** để không phải hỏi hệ điều hành cho từng yêu cầu. Tra cứu lỗi (không đủ quyền, tiến trình đã thoát) chỉ có nghĩa là “không rõ”: chương trình đó **được lọc như thường**; trên Windows nếu không đọc được `MainModule` thì dùng tên tiến trình + `.exe`.
- Luật khớp theo **tên tệp viết thường** (`discord.exe`), không theo đường dẫn: ứng dụng tự cập nhật sang thư mục mới (`app-1.0.9100`...) vẫn khớp. `Path` chỉ để hiển thị. Hệ quả: chương trình khác trùng tên tệp cũng được bỏ qua; đây không phải ranh giới bảo mật (giống bộ lọc người lớn, không có mật khẩu).
- `ObservedApps` ghi các chương trình đã thấy trong lần chạy này (tên, đường dẫn, số yêu cầu, lần thấy cuối; tối đa 300, đẩy cái cũ nhất ra) và chỉ báo `Changed` khi có chương trình **mới**, nên giao diện không phải dựng lại cho từng yêu cầu.

**Trong proxy** (`ProxyService`): `OnTunnelConnect` đặt `DecryptSsl = false` cho chương trình bị bỏ qua (kết nối đi thẳng, không bị giải mã — cũng là cách làm với ứng dụng ghim chứng chỉ) và `Handle` thoát ngay cho HTTP thường. Việc kiểm tra làm **trước** mọi thứ khác (bộ lọc người lớn, engine, SafeSearch). Công tắc tắt có hiệu lực từ yêu cầu kế tiếp; công tắc bật lại thì kết nối đã mở không giải mã vẫn như vậy cho đến khi đóng.

**Giao diện** (`Pages/AppsPage`): danh sách = chương trình đã thấy ∪ chương trình đang bị bỏ qua (nên công tắc đã tắt luôn bật lại được kể cả khi chương trình chưa chạy) ∪ chương trình đã hiện từ lúc mở trang (hàng không biến mất khi bật lại công tắc). Chỉ dựng lại hàng khi **tập chương trình** đổi; số yêu cầu cập nhật tại chỗ mỗi 3 giây. **Thêm ứng dụng…** mở hộp chọn tệp `.exe`; **Lọc lại tất cả** xóa danh sách bỏ qua. Chẩn đoán có dòng “Programs left alone” (chỉ số lượng, không có tên).

**Giới hạn:** chỉ thấy chương trình dùng proxy Windows (chương trình khác vốn không bị lọc); chương trình chạy dưới người dùng khác hoặc quyền quản trị có thể không tra được tên → được lọc như thường; tra bảng TCP và `MainModule` trên Windows **chưa chạy thử** (xem “Đã kiểm tra gì”).

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `src/PlutonShield.Core` | Toàn bộ logic: P/Invoke engine, tải/kiểm tra bộ lọc, proxy, chứng chỉ, proxy hệ thống, thống kê, `ShieldRuntime` (điểm ghép chung). Không phụ thuộc giao diện. |
| `src/PlutonShield.App` | WinUI 3 (không đóng gói MSIX), các trang, khay hệ thống. |
| `src/PlutonShield.Cli` | `plutonshield run | status | update | check <url> | trust-ca | untrust-ca | reset-proxy`. |
| `tests/PlutonShield.Core.Tests` | Bộ kiểm thử dạng console (không cần framework): `dotnet run --project tests/PlutonShield.Core.Tests`. |
| `tests/e2e` | Kiểm thử đầu-cuối trên Linux: proxy thật + Chromium thật + site thử cục bộ (`bash tests/e2e/run.sh`, xem README trong thư mục). Có workflow chạy tay `e2e (manual)` trên GitHub (chưa chạy lần nào). |
| `tests/e2e/adult.sh` | Kiểm thử đầu-cuối bộ lọc người lớn bằng proxy thật + curl: trang chặn (https/http/tên miền con), SafeSearch Google/Bing/DuckDuckGo/YouTube, tắt SafeSearch, tắt bộ lọc, tắt lọc HTTPS, tên miền loại trừ, và chương trình bị bỏ qua (`curl` bị bỏ qua thì không bị chặn/không bị áp SafeSearch/HTTPS không bị giải mã; `wget` bị bỏ qua thì `curl` vẫn bị chặn) (`sudo -E env "PATH=$PATH" bash tests/e2e/adult.sh`). Cũng chạy trong workflow `e2e (manual)`. |
| `tests/js` | Kiểm thử `runtime.js` (script chạy trong trang) bằng jsdom: `cd tests/js && npm install && npm test`. |
| `tools/` | `fetch-native.ps1`, `fetch-filters.ps1`, `build.ps1`. |

## Build (trên Windows)

Cần .NET SDK 10 (và Rust + MSVC nếu muốn tự build `neat_adblock.dll` bằng `-Build`).

```powershell
./tools/build.ps1            # tải neat_adblock.dll + bộ lọc, chạy test (C# và JS nếu có Node.js), publish ra dist\x64
./tools/build.ps1 -Arch arm64
```

Chạy `dist\x64\PlutonShield.exe`. Lần đầu bật bảo vệ, Windows sẽ hỏi xác nhận cài chứng chỉ gốc của Pluton Shield cho người dùng hiện tại.

`build.ps1` tạo bản **self-contained** (mang theo .NET, máy không cần cài .NET). Để tạo bộ cài `Setup.exe` từ `dist\<arch>`:

```powershell
.\tools\make-installer.ps1 -Arch x64 -Version 0.4.0   # cần Inno Setup 6 (tự cài bằng Chocolatey nếu thiếu); ra release\PlutonShield-v0.4.0-win-x64-Setup.exe
```

## Ký số (tùy chọn)

Không có chứng chỉ thì không có gì thay đổi: workflow phát hành vẫn tạo tệp chưa ký. Khi đã có chứng chỉ ký mã (ví dụ Certum “Open Source Code Signing in the Cloud”, cấp cho cá nhân, tên nhà phát hành là “Open Source Developer, <họ tên>”; hoặc chứng chỉ OV trên USB token), ký trên máy Windows của bạn sau khi workflow `release` chạy xong:

```powershell
# Certum SimplySign: mở SimplySign Desktop và đăng nhập trước. Lấy thumbprint của chứng chỉ:
Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert

gh auth login                      # một lần (cần GitHub CLI)
git fetch --tags; git checkout v0.8.4
./tools/sign-release.ps1 -Tag v0.8.4 -Thumbprint <thumbprint>
git checkout main
```

`sign-release.ps1` tải bản `.zip` mà CI đã build, ký các tệp do dự án tạo ra (app, CLI, `neat_adblock.dll`), tạo lại zip và bộ cài (ký cả bộ cài và trình gỡ), tính lại `.sha256` rồi tải đè lên Release. `-NoUpload` chỉ tạo tệp trong `release\signed` để xem trước. Địa chỉ đóng dấu thời gian mặc định là của Certum; chứng chỉ của hãng khác thì truyền `-TimestampUrl`.

Ký số không làm SmartScreen im ngay: chứng chỉ mới vẫn có thể bị cảnh báo cho tới khi đủ uy tín (nhiều người tải, ký đều bằng cùng một chứng chỉ). Sau khi phát hành bản đã ký, sửa đoạn nói “chưa ký số” trong README.

## Cài đặt (người dùng)

Tải `PlutonShield-v<số>-win-x64-Setup.exe` ở trang Releases (máy Intel/AMD; `arm64` chỉ cho Windows chạy chip ARM) và chạy. Cài cho **riêng người dùng hiện tại**, không cần quyền quản trị, vào `%LOCALAPPDATA%\Programs\PlutonShield`.

- Windows SmartScreen có thể cảnh báo vì bộ cài chưa ký số: bấm **More info → Run anyway**.
- Cài đè lên bản cũ được: bộ cài tự đóng Pluton Shield đang chạy (và trả lại cài đặt proxy của Windows) rồi thay tệp.
- Gỡ trong **Settings → Apps → Installed apps**: bộ cài đóng app, trả lại proxy, **xóa chứng chỉ gốc Pluton Shield** khỏi danh sách tin cậy (Windows sẽ hỏi xác nhận) và hỏi có xóa cài đặt/bộ lọc riêng ở `%LOCALAPPDATA%\PlutonShield` không.
- Bản `.zip` (giải nén và chạy `PlutonShield.exe`) vẫn có, kèm công cụ dòng lệnh `cli\` (cần .NET 10 runtime).

Nếu mất mạng sau khi app sập: chạy `plutonshield reset-proxy` (hoặc nút “Trả lại cài đặt proxy của Windows”).

**Tắt máy / khởi động lại / đăng xuất:** Windows kết thúc tiến trình ngay sau thông báo `WM_ENDSESSION` mà không chạy mã thoát của .NET, nên app lắng nghe thông báo đó và trả lại proxy trước. Nếu không, lần mở máy sau trình duyệt sẽ trỏ vào một proxy không ai trả lời (“mất mạng”) cho đến khi Pluton Shield chạy lại. Mất điện hoặc treo máy thì không có thông báo nào: mở Pluton Shield (app tự trả lại proxy cũ khi khởi động) hoặc dùng `reset-proxy`.

**Chế độ lọc** (`Filters/FilterProfiles.cs`, chọn ở Trang chủ): `AppSettings.FilterMode` là `standard` (mặc định: các tệp trong `FilterProfiles.StandardLists` cộng hai danh sách hệ thống theo vai trò `popup`/`document`; danh sách mới của bản sau **không** tự vào), `aggressive` (mọi danh sách, kể cả danh sách mới) hoặc `custom` (theo `DisabledLists`). Bật/tắt danh sách bằng tay chuyển sang `custom`, bắt đầu từ những gì đang bật. `DisabledLists` không bị đụng tới khi ở hai chế độ kia. Cài đặt cũ (chưa có `FilterMode`): đã tắt danh sách nào thì là `custom`, chưa tắt gì thì là `standard`. Nếu bộ lọc từ địa chỉ khác không có tên nào trong `StandardLists`, Standard giữ mọi danh sách bật.

**Danh sách chặn:** bản neat-filters có khoảng 70 danh sách (EasyList, uBlock, AdGuard, danh sách theo nước…). Lựa chọn Custom lưu danh sách bị tắt **theo tên tệp** (`DisabledLists`), nên ở chế độ này bản phát hành sau thêm danh sách mới thì danh sách đó mặc định bật. Khi nạp engine, thư mục ghép (cùng cơ chế với “Bộ lọc của tôi”, hard link) có `manifest.json` đã bỏ các mục bị tắt; `resources.json` không tắt được. Bấm nhiều công tắc liên tiếp chỉ nạp lại một lần (chờ 0,4 giây, bỏ qua nếu engine đang dùng đã đúng). Nhóm do app tự suy ra từ vai trò, cờ quốc gia trong tên và từ khóa trong tên tệp (neat-filters chưa ghi mục đích của từng danh sách); danh sách không khớp vào “Khác” và vẫn hoạt động bình thường. Tắt hết thì chỉ còn luật riêng của bạn.

**DNS cho cả máy** (`Network/SystemDns.cs`, `Network/DnsScripts.cs`, mặc định tắt): Cài đặt chọn Quad9 (chặn mã độc, lừa đảo) hoặc AdGuard DNS (thêm quảng cáo, theo dõi). Đổi DNS cần quyền quản trị, nên app mở lại chính nó với `--dns quad9|adguard|off` qua UAC; bản được nâng quyền chạy một đoạn Windows PowerShell (chỉ chứa hằng số trong mã) trên các card mạng vật lý, bật DNS over HTTPS nếu Windows hỗ trợ (cho phép lùi về DNS thường). DNS cũ được lưu ở `HKLM\SOFTWARE\PlutonShield\Dns` và trả lại khi chọn Tắt, khi đổi nhà cung cấp, hoặc khi gỡ cài đặt; card mạng nào đã bị đổi tay sau đó thì để nguyên. Card mạng gắn thêm sau khi bật chưa được đặt (chọn Tắt rồi chọn lại). Dòng lệnh: `plutonshield dns <quad9|adguard|off|status>`.

**Khởi động cùng Windows:** mục trong registry lưu **đường dẫn** của bản đang chạy; mỗi lần app mở nó tự sửa lại cho đúng (sau cài lại, đổi thư mục, di chuyển bản zip đường dẫn cũ sẽ sai và Windows im lặng không chạy gì). Bật công tắc trong app cũng bỏ trạng thái “Off” mà bạn từng đặt cho Pluton Shield trong Windows Settings → Apps → Startup. “Khởi động thu nhỏ vào khay” chỉ áp dụng cho lần chạy cùng Windows; tự mở app thì cửa sổ luôn hiện. Báo cáo chẩn đoán có dòng `Autostart` cho biết lệnh Windows sẽ chạy, tệp có còn không, và mục có bị tắt trong Windows không.

**Tự cập nhật ứng dụng:** app hỏi `https://api.github.com/repos/plutonlabs/shield/releases/latest` (bản chính thức mới nhất; bản nháp và pre-release bị bỏ qua) sau khoảng 45 giây kể từ lúc mở rồi cứ 12 giờ một lần (1 giờ sau một lần lỗi), và so với số phiên bản đã được ghi vào app lúc build (theo tag; `0.4.0-rc.1` cũ hơn `0.4.0`). Có bản mới thì app **tải sẵn** `PlutonShield-v<số>-win-<arch>-Setup.exe` vào `%LOCALAPPDATA%\PlutonShield\updates`, kiểm tra kích thước và SHA-256 trong tệp `.sha256` đi kèm, và hiện **biểu tượng chuông** “A new update is available.” trên mục Cài đặt (thanh bên thu gọn thì chỉ còn chuông có chấm, rê chuột để đọc chữ). Bấm vào đó mở trang cập nhật (phiên bản hiện tại/mới, ghi chú phát hành, **Cập nhật ngay**, Để sau). **Cập nhật ngay** chạy bộ cài ở chế độ im lặng (`/SILENT /SUPPRESSMSGBOXES /NORESTART /RELAUNCH=1`): bộ cài tự đóng app (trả lại proxy), thay tệp và mở lại app (`--restarted`; bảo vệ tự bật lại nếu trước đó đang bật). Không bao giờ cài mà bạn chưa bấm. Công tắc **Cài đặt → Tự kiểm tra và tải trước bản cập nhật của ứng dụng** tắt việc kiểm tra tự động (nút Kiểm tra cập nhật vẫn dùng được; khi đó bản cài được tải lúc bạn bấm Cập nhật ngay).

- Chỉ tải tệp có địa chỉ `https://github.com/plutonlabs/shield/releases/download/…`; tệp `.sha256` nằm cùng Release nên chỉ chống tải hỏng/cụt, **không** chống Release bị chiếm (chưa ký số; muốn chắc hơn thì ký bộ cài bằng một khóa riêng và nhúng khóa công khai vào app).
- Release vừa tạo mà chưa đủ tệp (workflow còn đang đính kèm) thì app coi là “chưa có bản mới” và hỏi lại lần sau.
- Muốn thử mà không cần phát hành: đặt biến môi trường `PLUTONSHIELD_FAKE_VERSION=0.0.1` rồi mở app (app tưởng mình là bản cũ nên bản phát hành mới nhất được coi là bản cập nhật).
- Bản chạy từ `.zip` cũng nhận thông báo, nhưng bộ cài sẽ cài một bản **riêng** vào `%LOCALAPPDATA%\Programs\PlutonShield` và mở bản đó (bản zip giữ nguyên).
- Cập nhật bộ lọc là việc khác, chạy riêng (trang Bộ lọc).

Dòng lệnh: `plutonshield run [--no-system-proxy]` (chỉ mở proxy trên `127.0.0.1:<cổng>`, không đụng cài đặt proxy Windows: dùng cho một trình duyệt riêng, ví dụ `chrome --proxy-server=127.0.0.1:8877`), `selftest`, `diag`, `status`, `update`, `check <url> [loại] [trang]`, `trust-ca`, `reset-proxy`.

## Phát hành bằng tag

Workflow `.github/workflows/release.yml` chạy khi bạn đẩy một **tag bắt đầu bằng `v`**: nó build x64 và arm64 (có chạy test), tạo bộ cài `PlutonShield-<tag>-win-<arch>-Setup.exe` và gói `PlutonShield-<tag>-win-<arch>.zip` (mỗi tệp kèm `.sha256`), rồi tạo GitHub Release với ghi chú tự sinh.

```bash
git add -A
git commit -m "Pluton Shield 0.3.0"
git push                                   # đẩy mã lên nhánh chính trước

git tag -a v0.3.0 -m "Pluton Shield 0.3.0"    # tạo tag
git push origin v0.3.0                     # đẩy tag => workflow "release" chạy, tạo Release sau vài phút
```

- Tên tag phải có dạng `vX.Y.Z` (bản chính thức) hoặc `vX.Y.Z-rc.1`, `vX.Y.Z-beta.1` (có dấu `-` thì được đánh dấu **pre-release**). Số phiên bản sau chữ `v` được ghi vào ứng dụng (hiện trong báo cáo chẩn đoán).
- Nên thử lần đầu bằng một tag pre-release (`v0.3.0-rc.1`); nếu ổn thì tạo `v0.3.0`.
- Tag sai hoặc build lỗi: xóa Release (trang Releases) rồi xóa tag, sửa, tạo lại:
  `git tag -d v0.3.0 && git push origin :refs/tags/v0.3.0`
- Mỗi lần phát hành tăng số: sửa lỗi nhỏ `v0.3.1`, thêm tính năng `v0.4.0`, thay đổi lớn `v1.0.0`.
- Có thể tạo Release trước trên trang GitHub (nút “Create a new release” + tag mới) hoặc chỉ đẩy tag: cả hai đều được. Nếu Release đã có, workflow giữ nguyên tiêu đề và ghi chú của bạn và chỉ **đính kèm** các tệp zip (`gh release upload --clobber`); nếu chưa có, nó tự tạo.
- Nếu `release` đỏ ở job `publish` mà `build` xanh: vào run đó bấm **Re-run failed jobs** (các tệp zip đã nằm trong Artifacts của run, không build lại).
- Workflow `build` vẫn chạy ở mỗi lần push và chỉ tạo artifact (không tạo Release): `PlutonShield-<arch>` (thư mục chạy được) và `PlutonShield-Setup-<arch>` (bộ cài thử, nén nhanh, phiên bản `0.0.0-ci`).

## Giới hạn đã biết

- **Firefox** từ bản 120 mặc định tin chứng chỉ gốc đã cài vào Windows (đọc cả kho của người dùng hiện tại), nên không cần cài riêng. Nếu hồ sơ nào đặt `security.enterprise_roots.enabled = false`, Cài đặt hiện cảnh báo và nút bật lại (`Security/FirefoxTrust.cs`): thêm một dòng có đánh dấu vào `user.js` của hồ sơ, gỡ dòng đó khi gỡ chứng chỉ hoặc gỡ cài đặt. Chỉ tìm hồ sơ ở thư mục mặc định (bản thường và bản Microsoft Store); không xử lý Firefox bị khóa bằng policy, hồ sơ đặt ở chỗ khác, hay các bản phái sinh (LibreWolf, Waterfox).
- Ứng dụng ghim chứng chỉ (certificate pinning) sẽ lỗi khi bị giải mã: thêm tên miền vào danh sách loại trừ. Một số tên miền Microsoft/Dropbox/Webex đã được loại sẵn.
- **Chặn popup** là phỏng đoán ở phía proxy: proxy không thấy “cửa sổ mới”, nên coi mọi điều hướng trang từ site khác (Sec-Fetch-Site: cross-site, hoặc Referer khác site) là ứng viên và hỏi danh sách popup của bộ lọc (`popups.txt`). Cửa sổ bị chặn tự đóng; nếu thực ra là bấm link trong cùng tab tới một tên miền có trong danh sách popup, bạn thấy trang “Pop-up blocked” và có thể quay lại hoặc thêm tên miền vào loại trừ. Không chặn được popup do script mở bằng `about:blank` rồi gán địa chỉ sau, hay popup mở từ trang không đi qua proxy.
- **Ẩn phần tử thủ tục / chung theo class/id** cần script chạy trong trang. Đã thử trong Chromium thật (CSP chặt, CSP không có `connect-src`, CSP đặt qua thẻ `<meta>`, gzip/brotli/chunked đều chạy), **chưa thử trong Firefox/Safari**. Script bị vô hiệu ở trang chặn cả nonce (hiếm). Nếu endpoint `plutonshield.invalid` không tới được, luật thủ tục vẫn chạy, chỉ phần “chung theo class/id” bị mất.
- Ở trang không có `generichide`, engine trả hàng nghìn selector chung (~380 KB CSS) và Pluton Shield chèn tất cả vào mỗi trang HTML (tối đa 20 000 selector). Đo trên Linux: thêm khoảng 5–15 ms mỗi trang HTML; trình duyệt vẫn phải phân tích CSS đó. Nếu thấy chậm, tắt “Ẩn các khối quảng cáo trong trang” trong Cài đặt.
- Luật sai cú pháp trong “Bộ lọc của tôi” bị engine bỏ qua mà không báo (dùng ô “Thử một địa chỉ” để kiểm tra luật chặn; luật ẩn phần tử thì mở một trang thật).
- **Chống theo dõi** (`Proxy/TrackingProtection.cs`, tắt mặc định) chỉ áp dụng cho request HTTPS của trình duyệt có `Sec-Fetch-Site: cross-site`. Cookie do script trong khung tự ghi (`document.cookie`) không chặn được; khung của bên thứ ba gọi về chính nó (`same-origin`) vẫn gửi cookie. Trang đã cho phép từ nhật ký lọc được bỏ qua.
- **Cho phép trang** (từ nhật ký lọc) nhận ra trang qua `Referer`/`Origin`: request phát ra từ bên trong khung (iframe) của site khác vẫn bị lọc, và request không có cả hai header thì không biết thuộc trang nào.
- **Bỏ qua theo chương trình** nhận ra chương trình bằng tên tệp, không bằng chữ ký số; chương trình chạy dưới người dùng khác hoặc quyền quản trị có thể không tra được.
- Chưa có: chạy như dịch vụ Windows, ngôn ngữ thứ ba.
- Chứng chỉ gốc có hiệu lực ~13 tháng; khi hết hạn app tạo cái mới và cần cài lại.
- Trình cập nhật không đi qua proxy hệ thống (để khỏi vòng lặp), nên mạng bắt buộc dùng proxy công ty sẽ không cập nhật được.

## Đã kiểm tra gì

| Phần | Cách kiểm tra |
|---|---|
| Đọc/kiểm tra manifest, tải bản phát hành thật, kiểm tra SHA-256, cache engine | Chạy thật với `neat-filters` release thật (lần 2 = “up to date”, nạp lại từ cache) |
| Engine qua P/Invoke | Chạy thật với `libneat_adblock.so` build từ repo (chặn/redirect/CSP/cosmetic) |
| Phân loại request, luật host, CSP nonce, chèn HTML (cả mức byte), data: URL, cài đặt, DPAPI-wrapper (nhánh không-Windows) | `tests/PlutonShield.Core.Tests` — chạy qua |
| Chặn popup (nhận diện điều hướng cross-site, danh sách `popups.txt` thật), luật ẩn thủ tục + selector chung (`CosmeticBuilder`) | `tests/PlutonShield.Core.Tests` + chạy với engine thật và bộ luật thật |
| `runtime.js` (`:has-text`, `:upward`, `:matches-path`, `:matches-attr`, `:remove`, `:remove-attr`, ẩn theo class/id, giới hạn tần suất, chạy một lần mỗi cửa sổ) | `tests/js` — 11 test trong jsdom; payload thật do engine thật sinh ra cũng được nạp vào jsdom |
| Bộ lọc tùy chọn (`ComposedRelease`, nạp lại engine, luật tùy chọn chặn/ẩn thật qua engine) | `tests/PlutonShield.Core.Tests` + chạy với engine thật |
| Văn bản vi/en (khóa đủ hai ngôn ngữ, tham số `{n}` khớp nhau, đổi ngôn ngữ, trang chặn/popup) | `tests/PlutonShield.Core.Tests` |
| Tự cập nhật: so phiên bản (rc, số, `+build`), đọc trả lời của GitHub (nháp/pre-release/thiếu tệp/địa chỉ lạ/kích thước), tải + kiểm tra SHA-256 (hỏng, cụt, dài quá, `.sha256` sai), `AppUpdateService` (trạng thái, lỗi, lịch, dọn tệp cũ), mọi khóa chữ dùng trong cửa sổ đều có vi và en | `tests/PlutonShield.Core.Tests` (`UpdateTests.cs`) với máy chủ giả; **chưa thử với GitHub thật** |
| Chặn nội dung người lớn: đọc/lọc danh sách (bình luận, đuôi `.com`, ký tự lạ, trùng), khớp tên miền cha, tải + kiểm tra (`optional.json` sai schema/id/kind, tên tệp không an toàn, sha256 sai, size sai, quá lớn, danh sách rỗng, địa chỉ không phải https, 404/500, hủy), tệp lưu bị sửa, giữ danh sách cũ khi cập nhật lỗi, `SafeSearch.For` (Google nhiều đuôi, Bing, DuckDuckGo, YouTube, tên miền giả), trang chặn, giá trị mặc định cài đặt | `tests/PlutonShield.Core.Tests` (`AdultTests.cs`) với máy chủ giả |
| Bật/tắt công tắc khi app đang chạy (`ShieldRuntime`): nạp bản đã lưu, báo lỗi cập nhật mà vẫn chặn, tắt thì giải phóng, bật/tắt liên tục 20 lần vẫn kết thúc đúng | chạy tay trên Linux với `ShieldRuntime` thật (chưa thành test trong repo) |
| Chặn người lớn + SafeSearch qua proxy thật: trang chặn (https, http, tên miền con), ảnh trả rỗng, SafeSearch của Google/Bing/DuckDuckGo/YouTube, tắt SafeSearch, tắt bộ lọc, tắt lọc HTTPS (từ chối kết nối), tên miền loại trừ; xem trang chặn trong Chromium (vi) và nút “Quay lại” | `tests/e2e/adult.sh` — 25 kiểm tra đạt (gồm 5 kiểm tra chương trình bị bỏ qua, xem dưới). Thử riêng một lần bằng tay với **bản phát hành neat-filters thật** (84 961 tên miền, đã tải, kiểm tra sha256, chặn `pornhub.com` và `xhamster.com`) |
| Chương trình bị bỏ qua: tên tệp (đường dẫn Windows/Linux, hoa thường, thư mục có số phiên bản, thư mục không phải chương trình), tên hợp lệ, tra cứu tiến trình (nhớ 60 giây, tra lỗi chỉ là “không rõ” và không lặp lại, PID không hợp lệ/System, hàng trăm tiến trình, tra tiến trình thật của chính chương trình kiểm thử), danh sách đã thấy (`Changed` chỉ khi có chương trình mới, thứ tự, đường dẫn mới, đường dẫn trống không xóa đường dẫn cũ, giới hạn), cài đặt (mặc định, tệp cũ, `Normalize`: viết thường, trùng, `..\`, `/`, rỗng, đường dẫn quá dài/ký tự điều khiển, null, tối đa 500, `Clone`) | `tests/PlutonShield.Core.Tests` (`AppRuleTests.cs`) |
| Chương trình bị bỏ qua qua proxy thật: Titanium nhận ra `curl` bằng PID (Linux, `/proc`); `curl` bị bỏ qua thì trang người lớn https/http không bị chặn, không áp SafeSearch, HTTPS đi thẳng (kiểm tra bằng chứng chỉ thật, không `-k`); `wget` bị bỏ qua thì `curl` vẫn bị chặn | `tests/e2e/adult.sh` (kịch bản `program-left-alone`, `other-program-left-alone`) |
| **Chưa kiểm tra (cần Windows):** tra PID trên Windows (`GetExtendedTcpTable` trong Titanium), `Process.MainModule` với tiến trình khác người dùng/quyền quản trị, trang `AppsPage` (XAML, hộp chọn tệp `FileOpenPicker`, công tắc) | Chưa chạy; xem “Giới hạn đã biết” |
| `ProxyService`, `CertificateService`, `ShieldRuntime`, CLI (Titanium 8.0.2 biên dịch từ mã nguồn, BouncyCastle từ mã nguồn) | `tests/e2e` + chạy tay trên Linux: HTTP/HTTPS giải mã, chứng chỉ upstream tự ký bị từ chối (502), chặn host, trang chặn, WebSocket, SSE, POST 5 MB, tải 300 MB (~500 MB/s, RAM không tăng), 200 yêu cầu song song, `selftest` |
| Chromium thật qua proxy: ẩn phần tử, `:has-text`, ẩn theo class/id qua `plutonshield.invalid`, CSP (header, thiếu connect-src, thẻ meta), nén, popup | `tests/e2e/check.js` — 45 kiểm tra đều đạt |
| `SystemProxy` (registry), `StartupRegistration`, DPAPI, cài chứng chỉ vào kho Windows, WinUI App (gồm các trang mới, thẻ “Chặn nội dung người lớn”, chuông cập nhật và trang cập nhật, `L.cs`, đổi ngôn ngữ tại chỗ, nút kiểm tra, ô thử địa chỉ), khay, chạy bộ cài im lặng và tự mở lại (`/RELAUNCH=1`) | **Chưa biên dịch, chưa chạy** (cần Windows) |
| Firefox, Edge/Chrome trên Windows | **Chưa thử** (Chromium trên Linux đã thử) |
