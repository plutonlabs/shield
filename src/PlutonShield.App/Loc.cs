using System.Globalization;
using System.Text.RegularExpressions;

namespace PlutonShield.App;

/// <summary>All texts of the window, in Vietnamese and English. <c>T("key")</c> gives the one for the language in use.</summary>
public static class Loc
{
    // key -> (vi, en)
    private static readonly Dictionary<string, (string vi, string en)> Texts = new()
    {
        ["on"] = ("Bật", "On"),
        ["off"] = ("Tắt", "Off"),

        ["nav.home"] = ("Trang chủ", "Home"),
        ["nav.filters"] = ("Bộ lọc", "Filters"),
        ["nav.lists"] = ("Danh sách chặn", "Filter lists"),
        ["nav.apps"] = ("Ứng dụng", "Apps"),
        ["nav.custom"] = ("Bộ lọc của tôi", "My filters"),
        ["nav.stats"] = ("Thống kê", "Statistics"),
        ["nav.settings"] = ("Cài đặt", "Settings"),
        ["nav.about"] = ("Giới thiệu", "About us"),

        ["about.title"] = ("Giới thiệu", "About us"),
        ["about.company"] = ("The Pluton Company phát triển phần mềm dành cho Windows, đặt quyền riêng tư của người dùng làm trọng tâm và công khai mã nguồn. Chúng tôi tin rằng mỗi người đều có quyền quyết định thông tin nào về mình được chia sẻ với các trang web.", "The Pluton Company develops privacy-focused software for Windows, with publicly available source code. We believe that everyone has the right to decide what information websites may learn about them."),
        ["about.shield"] = ("Pluton Shield là sản phẩm của The Pluton Company. Đây là phần mềm miễn phí giúp ngăn chặn quảng cáo và trình theo dõi trên Windows 10 và Windows 11, hoạt động với các trình duyệt và nhiều ứng dụng mà không yêu cầu cài đặt tiện ích mở rộng.", "Pluton Shield is a product of The Pluton Company. It is a free application that blocks advertisements and trackers on Windows 10 and Windows 11. It works with web browsers and many applications, and requires no browser extension."),
        ["about.commitments"] = ("Cam kết của chúng tôi", "Our commitments"),
        ["about.privacy"] = ("Quyền riêng tư", "Privacy"),
        ["about.privacy.text"] = ("Pluton Shield không yêu cầu tài khoản, không hiển thị quảng cáo và không theo dõi người dùng. Phần mềm không gửi lịch sử duyệt web của quý vị đi bất cứ đâu.", "Pluton Shield requires no account, displays no advertising and does not track its users. It does not send your browsing history anywhere."),
        ["about.transparency"] = ("Minh bạch", "Transparency"),
        ["about.transparency.text"] = ("Mã nguồn được công bố theo giấy phép GPL-3.0.", "The source code is published under the GPL-3.0 license."),
        ["about.free"] = ("Miễn phí", "Accessibility"),
        ["about.free.text"] = ("Phần mềm được cung cấp miễn phí cho mọi người dùng.", "The software is provided free of charge to all users."),
        ["about.thanks"] = ("Chúng tôi trân trọng cảm ơn các cộng đồng đã và đang duy trì những bộ lọc mã nguồn mở.", "We gratefully acknowledge the communities that maintain the open filter lists."),
        ["about.website"] = ("Trang web", "Website"),
        ["about.report"] = ("Báo cáo sự cố", "Report an issue"),

        ["nav.update"] = ("Có bản cập nhật mới.", "A new update is available."),

        ["update.title"] = ("Cập nhật ứng dụng", "App update"),
        ["update.versions"] = ("Phiên bản hiện tại: {0} · Phiên bản mới: {1}", "Current version: {0} · New version: {1}"),
        ["update.notes"] = ("Có gì mới", "What's new"),
        ["update.nonotes"] = ("Bản phát hành này chưa có ghi chú.", "This release has no notes."),
        ["update.now"] = ("Cập nhật ngay", "Update now"),
        ["update.later"] = ("Để sau", "Later"),
        ["update.github"] = ("Xem trên GitHub", "View on GitHub"),
        ["update.hint"] = ("Pluton Shield sẽ đóng, cài bản mới và tự mở lại. Nếu bảo vệ đang bật thì nó tự bật lại.", "Pluton Shield will close, install the update and open again. If protection is on, it comes back on by itself."),
        ["update.downloading"] = ("Đang tải bản cập nhật… {0}%", "Downloading the update… {0}%"),
        ["update.ready"] = ("Đã tải xong và kiểm tra. Sẵn sàng cài.", "Downloaded and verified. Ready to install."),
        ["update.waiting"] = ("Bản cập nhật sẽ được tải khi bạn bấm Cập nhật ngay.", "The update is downloaded when you press Update now."),
        ["update.installing"] = ("Đang mở trình cài đặt…", "Starting the installer…"),
        ["update.fail"] = ("Không tải được bản cập nhật: {0}", "Could not download the update: {0}"),
        ["update.installfail"] = ("Không mở được trình cài đặt: {0}", "Could not start the installer: {0}"),
        ["update.none"] = ("Hiện không có bản cập nhật nào.", "There is no update right now."),

        ["home.on"] = ("Bảo vệ đang bật", "Protection is on"),
        ["home.on.sub"] = ("Chặn quảng cáo và theo dõi cho trình duyệt và ứng dụng của bạn. Bộ lọc: {0}.", "Blocking ads and trackers for your browser and apps. Filters: {0}."),
        ["home.starting.title"] = ("Đang bật bảo vệ…", "Turning protection on…"),
        ["home.error"] = ("Không bật được bảo vệ", "Could not turn protection on"),
        ["home.off"] = ("Bảo vệ đang tắt", "Protection is off"),
        ["home.toggle"] = ("Bật hoặc tắt bảo vệ", "Turn protection on or off"),
        ["home.off.sub"] = ("Bật để chặn quảng cáo và theo dõi.", "Turn it on to block ads and trackers."),
        ["mode.standard"] = ("Standard", "Standard"),
        ["mode.aggressive"] = ("Aggressive", "Aggressive"),
        ["mode.custom"] = ("Custom", "Custom"),
        ["mode.standard.hint"] = ("Khuyên dùng: chặn quảng cáo, theo dõi và mã độc, ít làm lỗi trang.", "Recommended: blocks ads, trackers and malware, and rarely breaks sites."),
        ["mode.aggressive.hint"] = ("Bật mọi danh sách: chặn nhiều hơn, nhưng một số trang có thể bị lỗi.", "Every list is on: blocks more, but some sites may break."),
        ["mode.custom.hint"] = ("Theo lựa chọn của bạn ở trang Danh sách chặn.", "Your own choice from the Filter lists page."),
        ["home.nofilters.value"] = ("chưa có", "none yet"),
        ["home.cert.title"] = ("Cần chứng chỉ Pluton Shield để lọc trang HTTPS", "The Pluton Shield certificate is needed to filter HTTPS pages"),
        ["home.cert.msg"] = ("Windows sẽ hỏi bạn xác nhận khi cài chứng chỉ. Chứng chỉ được tạo trên máy này và khóa riêng không rời khỏi máy.", "Windows will ask you to confirm the installation. The certificate is created on this computer and its private key never leaves it."),
        ["home.cert.button"] = ("Cài chứng chỉ", "Install certificate"),
        ["home.nofilters.title"] = ("Chưa có bộ lọc", "No filters yet"),
        ["home.nofilters.msg"] = ("Mở trang Bộ lọc và bấm Cập nhật ngay.", "Open the Filters page and press Update now."),
        ["home.blocked.run"] = ("Đã chặn (lần chạy này)", "Blocked (this run)"),
        ["home.blocked.total"] = ("Tổng số đã chặn", "Blocked in total"),
        ["home.pages"] = ("Trang đã dọn sạch", "Pages cleaned"),
        ["home.requests"] = ("Yêu cầu đã xử lý", "Requests handled"),
        ["home.test"] = ("Kiểm tra bảo vệ", "Test protection"),
        ["home.test.hint"] = ("Kiểm tra xem bộ lọc, proxy, chứng chỉ HTTPS và cài đặt Windows có hoạt động không. Không gửi gì ra Internet.", "Checks that the filters, the proxy, the HTTPS certificate and the Windows setting all work. Nothing is sent to the Internet."),
        ["home.test.off"] = ("Hãy bật bảo vệ trước rồi kiểm tra lại.", "Turn protection on first, then test again."),
        ["home.test.pass"] = ("Mọi thứ hoạt động tốt.", "Everything works."),
        ["home.test.fail"] = ("Có vấn đề, xem các dòng bên dưới. Bạn có thể sao chép báo cáo ở Cài đặt → Khắc phục sự cố.", "Something is wrong, see the lines below. You can copy a report in Settings → Troubleshooting."),
        ["selftest.filters"] = ("Đã nạp bộ lọc", "Filters loaded"),
        ["selftest.proxy"] = ("Proxy đang chạy", "Proxy running"),
        ["selftest.https"] = ("Kết nối HTTPS qua Pluton Shield", "HTTPS through Pluton Shield"),
        ["selftest.rules"] = ("Luật chặn quảng cáo", "Ad-blocking rules"),
        ["selftest.system"] = ("Windows dùng Pluton Shield", "Windows uses Pluton Shield"),

        ["lists.title"] = ("Danh sách chặn", "Filter lists"),
        ["lists.intro"] = ("Bật hoặc tắt từng danh sách bộ lọc. Danh sách đã tắt không được dùng để chặn. Thay đổi được áp dụng sau vài giây và được giữ lại khi bộ lọc cập nhật.", "Turn each filter list on or off. A list that is off is not used for blocking. Changes apply within a few seconds and are kept when the filters update."),
        ["lists.summary"] = ("{0} / {1} danh sách đang bật", "{0} of {1} lists on"),
        ["lists.applying"] = ("Đang áp dụng thay đổi…", "Applying changes…"),
        ["lists.applied"] = ("Đã áp dụng", "Applied"),
        ["lists.search"] = ("Tìm danh sách (tên, quốc gia, tên tệp)…", "Search lists (name, country, file name)…"),
        ["lists.reset"] = ("Về Standard", "Back to Standard"),
        ["lists.mode"] = ("Chế độ: {0}. Bật hoặc tắt một danh sách sẽ chuyển sang Custom.", "Mode: {0}. Switching a list on or off changes it to Custom."),
        ["lists.group.on"] = ("Bật cả nhóm", "Turn group on"),
        ["lists.group.off"] = ("Tắt cả nhóm", "Turn group off"),
        ["lists.nomatch"] = ("Không có danh sách nào khớp.", "No list matches."),
        ["lists.warn.none"] = ("Tất cả danh sách đang tắt: ngoài luật riêng của bạn, sẽ không chặn gì.", "All lists are off: apart from your own rules, nothing is blocked."),
        ["lists.detail"] = ("{0} quy tắc mạng · {1} quy tắc ẩn phần tử · {2}", "{0} network rules · {1} element-hiding rules · {2}"),
        ["lists.strong"] = ("Mạnh (chặn nhiều hơn, có thể làm hỏng vài trang)", "Strong (blocks more, may break some sites)"),
        ["lists.role.popup"] = ("Chặn cửa sổ bật lên (pop-up)", "Pop-up window blocking"),
        ["lists.role.document"] = ("Luật cho cả trang (trang cảnh báo, trang bị chặn)", "Whole-page rules (warning and blocked pages)"),
        ["lists.custom.hint"] = ("Luật riêng của bạn nằm ở mục “Bộ lọc của tôi” và luôn được dùng.", "Your own rules are under “My filters” and are always used."),

        ["apps.title"] = ("Ứng dụng", "Apps"),
        ["apps.intro"] = ("Chọn ứng dụng nào Pluton Shield được lọc. Tắt công tắc của một ứng dụng thì Shield bỏ qua hoàn toàn ứng dụng đó: không giải mã HTTPS, không chặn quảng cáo hay trang người lớn, không áp SafeSearch. Hữu ích khi một ứng dụng bị lỗi hoặc không chịu kết nối vì bộ lọc.", "Choose which programs Pluton Shield filters. Turn a program's switch off and Shield leaves it completely alone: it does not open its HTTPS connections, block ads or adult sites, or apply SafeSearch. Useful when a program breaks or refuses to connect because of the filter."),
        ["apps.note"] = ("Danh sách chỉ có những ứng dụng đã kết nối qua Pluton Shield từ lúc Pluton Shield mở; hãy mở ứng dụng cần tìm và để nó tải một thứ gì đó. Ứng dụng không dùng proxy của Windows thì vốn không bị lọc. Ứng dụng được nhận ra theo tên tệp (ví dụ discord.exe), nên công tắc vẫn đúng sau khi ứng dụng tự cập nhật.", "Only programs that have connected through Pluton Shield since it started are listed: open the program you are looking for and let it load something. Programs that do not use the Windows proxy are not filtered anyway. A program is recognised by its file name (for example discord.exe), so its switch still holds after the program updates itself."),
        ["apps.add"] = ("Thêm ứng dụng…", "Add a program…"),
        ["apps.reset"] = ("Lọc lại tất cả", "Filter all again"),
        ["apps.empty"] = ("Chưa thấy ứng dụng nào. Hãy bật bảo vệ và dùng thử trình duyệt hoặc một ứng dụng khác.", "No program seen yet. Turn protection on and use your browser or another program."),
        ["apps.on"] = ("Đang lọc", "Filtered"),
        ["apps.off"] = ("Bỏ qua", "Left alone"),
        ["apps.requests"] = ("{0} yêu cầu từ lúc mở Pluton Shield", "{0} requests since Pluton Shield started"),
        ["apps.notseen"] = ("Chưa thấy trong lần chạy này", "Not seen since Pluton Shield started"),
        ["adult.title"] = ("Chặn nội dung người lớn", "Block adult content"),
        ["adult.intro"] = ("Chặn các trang web người lớn bằng danh sách HaGeZi NSFW (hàng chục nghìn tên miền). Danh sách chỉ được tải về khi bạn bật công tắc này. Ai dùng máy này cũng có thể bật hoặc tắt: không có mật khẩu.", "Blocks adult websites with the HaGeZi NSFW list (tens of thousands of domains). The list is downloaded only when you turn this on. Anyone using this PC can switch it on or off: there is no password."),
        ["adult.status.downloading"] = ("Đang tải danh sách…", "Getting the list…"),
        ["adult.status.ready"] = ("Đang chặn {0} tên miền (bộ lọc {1})", "Blocking {0} domains (filters {1})"),
        ["adult.status.stale"] = ("Đang dùng danh sách đã lưu ({0} tên miền). Lần cập nhật gần nhất lỗi: {1}", "Using the saved list ({0} domains). The last update failed: {1}"),
        ["adult.status.failed"] = ("Chưa lấy được danh sách: {0}. Pluton Shield sẽ thử lại sau mỗi 10 phút.", "Could not get the list: {0}. Pluton Shield tries again every 10 minutes."),
        ["adult.retry"] = ("Thử lại", "Try again"),
        ["adult.safesearch"] = ("Giữ SafeSearch luôn bật", "Keep SafeSearch on"),
        ["adult.safesearch.hint"] = ("Ép chế độ an toàn của Google, Bing, DuckDuckGo và YouTube (YouTube ở mức “Vừa phải”). Chỉ có tác dụng khi lọc HTTPS đang bật.", "Forces the safe mode of Google, Bing, DuckDuckGo and YouTube (YouTube at “Moderate”). It only works while HTTPS filtering is on."),
        ["adult.noprotection"] = ("Bảo vệ đang tắt, nên bộ lọc này chưa chặn gì. Hãy bật bảo vệ ở Trang chủ.", "Protection is off, so this filter is not blocking anything yet. Turn protection on from Home."),
        ["adult.needhttps"] = ("Lọc HTTPS đang tắt: Pluton Shield chỉ có thể từ chối kết nối tới trang người lớn (trình duyệt báo lỗi thay vì hiện trang giải thích) và không giữ được SafeSearch. Bật lại ở Cài đặt → HTTPS.", "HTTPS filtering is off: Pluton Shield can only refuse connections to adult websites (the browser shows an error instead of an explanation) and cannot keep SafeSearch on. Turn it on in Settings → HTTPS."),
        ["adult.limits"] = ("Giới hạn: bộ lọc dựa trên danh sách nên không bắt được mọi trang; nó không ngăn được VPN, Tor hoặc trình duyệt được đặt để bỏ qua proxy của Windows, và chỉ áp dụng cho tài khoản Windows này. Các trang bạn đã loại trừ trong Cài đặt không bị chặn.", "Limits: it works from a list, so it cannot catch every site; it does not stop a VPN, Tor or a browser set to ignore the Windows proxy, and it covers this Windows account only. Sites you excluded in Settings are never blocked."),
        ["cat.ads"] = ("Quảng cáo", "Ads"),
        ["cat.privacy"] = ("Theo dõi và quyền riêng tư", "Tracking and privacy"),
        ["cat.security"] = ("Mã độc và lừa đảo", "Malware and scams"),
        ["cat.annoyances"] = ("Phiền toái (cookie, tiện ích, mạng xã hội…)", "Annoyances (cookies, widgets, social…)"),
        ["cat.fixes"] = ("Sửa lỗi trang", "Site fixes"),
        ["cat.regional"] = ("Theo ngôn ngữ / quốc gia", "By language / country"),
        ["cat.system"] = ("Danh sách hệ thống (pop-up, luật cả trang)", "System lists (pop-ups, whole-page rules)"),
        ["cat.other"] = ("Khác", "Other"),
        ["filters.title"] = ("Bộ lọc", "Filters"),
        ["filters.version"] = ("Phiên bản: {0}", "Version: {0}"),
        ["filters.none"] = ("Chưa có bộ lọc.", "No filters yet."),
        ["filters.rules"] = ("{0} quy tắc mạng · {1} quy tắc ẩn phần tử", "{0} network rules · {1} element-hiding rules"),
        ["filters.lastcheck"] = ("Kiểm tra lần cuối: {0}", "Last checked: {0}"),
        ["filters.nocheck"] = ("Chưa kiểm tra trong lần chạy này.", "Not checked yet in this run."),
        ["filters.update"] = ("Cập nhật ngay", "Update now"),
        ["filters.updated"] = ("Đã cập nhật", "Updated"),
        ["filters.updated.msg"] = ("Phiên bản {0}", "Version {0}"),
        ["filters.uptodate"] = ("Đã là bản mới nhất", "Already up to date"),
        ["filters.failed"] = ("Cập nhật thất bại", "Update failed"),
        ["filters.note"] = ("Bộ lọc được tải từ bản phát hành mới nhất của plutonlabs/neat-filters trên GitHub. Chỉ các tệp đã thay đổi mới được tải lại, và mỗi tệp được kiểm tra kích thước và SHA-256 trước khi dùng.", "Filters come from the latest release of plutonlabs/neat-filters on GitHub. Only changed files are downloaded again, and every file's size and SHA-256 are checked before use."),
        ["progress.manifest"] = ("Đang tải manifest.json...", "Downloading manifest.json..."),
        ["progress.file"] = ("Đang tải {0} ({1}/{2})...", "Downloading {0} ({1}/{2})..."),

        ["stats.title"] = ("Thống kê", "Statistics"),
        ["stats.summary"] = ("Từ {0}: {1} yêu cầu đã bị chặn. Lần chạy này: {2} yêu cầu, {3} bị chặn, {4} được thay thế an toàn, {5} bỏ tham số theo dõi, {6} trang đã ẩn quảng cáo, {7} popup bị chặn.", "Since {0}: {1} requests blocked. This run: {2} requests, {3} blocked, {4} replaced safely, {5} tracking parameters removed, {6} pages cleaned, {7} pop-ups blocked."),
        ["stats.top"] = ("Tên miền bị chặn nhiều nhất", "Most blocked hosts"),
        ["stats.recent"] = ("Nhật ký lọc", "Filtering log"),
        ["stats.log.hint"] = ("Trang bị lỗi? Cho phép mục tương ứng rồi tải lại trang. Nhật ký đứng yên khi bạn rê chuột vào, và không được lưu xuống đĩa.", "A page is broken? Allow the entry that causes it, then reload the page. The log holds still while the pointer is over it, and is not saved to disk."),
        ["stats.log.pause"] = ("Tạm dừng", "Pause"),
        ["stats.log.page"] = ("trên {0}", "on {0}"),
        ["stats.allow.host"] = ("Cho phép tên miền", "Allow domain"),
        ["stats.allow.site"] = ("Tắt chặn trên trang", "Allow on this site"),
        ["stats.allow.host.tip"] = ("Không chặn {0} nữa, ở mọi trang.", "Stop blocking {0}, on every site."),
        ["stats.allow.site.tip"] = ("Không chặn gì trên các trang của {0}.", "Block nothing on the pages of {0}."),
        ["stats.allow.done"] = ("Đã cho phép {0}. Hãy tải lại trang trong trình duyệt.", "{0} is now allowed. Reload the page in your browser."),
        ["stats.allowed"] = ("Đã cho phép", "Allowed"),
        ["stats.allowed.none"] = ("Chưa có mục nào.", "Nothing yet."),
        ["stats.allowed.host"] = ("Tên miền", "Domain"),
        ["stats.allowed.site"] = ("Trang", "Site"),
        ["stats.allowed.remove"] = ("Gỡ", "Remove"),

        ["custom.title"] = ("Bộ lọc của tôi", "My filters"),
        ["custom.intro"] = ("Viết quy tắc của riêng bạn, mỗi dòng một quy tắc (cú pháp Adblock Plus / uBlock Origin). Dòng bắt đầu bằng ! là ghi chú. Dòng không hợp lệ bị bỏ qua.", "Write your own rules, one per line (Adblock Plus / uBlock Origin syntax). Lines starting with ! are comments. Invalid lines are ignored."),
        ["custom.examples"] = ("Ví dụ:", "Examples:"),
        ["custom.example1"] = ("||ads.example.com^                      chặn một tên miền", "||ads.example.com^                      block a host"),
        ["custom.example2"] = ("example.com##.banner                    ẩn phần tử trên example.com", "example.com##.banner                    hide an element on example.com"),
        ["custom.example3"] = ("example.com##div:has-text(Sponsored)    ẩn khối chứa chữ “Sponsored”", "example.com##div:has-text(Sponsored)    hide blocks that contain “Sponsored”"),
        ["custom.example4"] = ("@@||example.org^$document              không lọc trang này", "@@||example.org^$document              never filter this site"),
        ["custom.save"] = ("Lưu và áp dụng", "Save and apply"),
        ["custom.try"] = ("Thử một địa chỉ", "Try an address"),
        ["custom.try.hint"] = ("Xem các luật (kể cả luật của bạn) sẽ làm gì với một yêu cầu. Để trống ô trang = yêu cầu đến từ một trang web khác (bên thứ ba).", "See what the rules, yours included, would do with a request. Leave the page empty to test a request that comes from another website (third party)."),
        ["custom.try.url"] = ("Địa chỉ cần thử", "Address to test"),
        ["custom.try.page"] = ("Trang đang mở (không bắt buộc)", "Page it is loaded from (optional)"),
        ["custom.try.type"] = ("Loại", "Type"),
        ["custom.try.button"] = ("Thử", "Test"),
        ["custom.try.badurl"] = ("Hãy nhập địa chỉ đầy đủ, bắt đầu bằng http:// hoặc https://", "Enter a full address starting with http:// or https://"),
        ["custom.try.wait"] = ("Các luật vừa lưu đang được áp dụng, hãy thử lại sau ít giây.", "Your rules are still being applied, try again in a few seconds."),
        ["custom.try.noengine"] = ("Chưa có bộ lọc nào được nạp.", "No filters are loaded yet."),
        ["custom.try.allow"] = ("Cho qua", "Allowed"),
        ["custom.try.block"] = ("Bị chặn", "Blocked"),
        ["custom.try.redirect"] = ("Bị thay bằng nội dung vô hại", "Replaced with a harmless stand-in"),
        ["custom.try.rewrite"] = ("Cho qua nhưng đã bỏ bớt tham số: {0}", "Allowed, but parameters were removed: {0}"),
        ["custom.saved"] = ("Đã áp dụng lúc {0} · {1} dòng quy tắc", "Applied at {0} · {1} rule lines"),
        ["custom.box"] = ("Quy tắc của bạn", "Your rules"),

        ["settings.title"] = ("Cài đặt", "Settings"),
        ["settings.general"] = ("Chung", "General"),
        ["settings.language"] = ("Ngôn ngữ", "Language"),
        ["settings.language.auto"] = ("Tự động (theo Windows)", "Automatic (Windows language)"),
        ["settings.startwithwindows"] = ("Khởi động cùng Windows", "Start with Windows"),
        ["settings.startminimized"] = ("Khởi động thu nhỏ vào khay hệ thống", "Start minimized to the tray"),
        ["settings.filters"] = ("Bộ lọc", "Filters"),
        ["settings.autoupdate"] = ("Tự động cập nhật bộ lọc", "Update filters automatically"),
        ["settings.interval"] = ("Kiểm tra mỗi (giờ)", "Check every (hours)"),
        ["settings.popups"] = ("Chặn cửa sổ popup quảng cáo", "Block advertising pop-up windows"),
        ["settings.cosmetic"] = ("Ẩn các khối quảng cáo trong trang (lọc phần tử)", "Hide ad blocks inside pages (element hiding)"),
        ["settings.privacy"] = ("Chống theo dõi", "Tracking protection"),
        ["settings.referrer"] = ("Rút gọn referrer gửi sang trang khác", "Trim the referrer sent to other sites"),
        ["settings.referrer.hint"] = ("Trang khác chỉ biết bạn đến từ trang web nào, không biết địa chỉ cụ thể. Nhiều trình duyệt đã làm sẵn việc này.", "Other sites learn which site you come from, not which page. Many browsers already do this."),
        ["settings.cookies"] = ("Chặn cookie bên thứ ba", "Block third-party cookies"),
        ["settings.cookies.hint"] = ("Có thể làm hỏng đăng nhập nhúng, khung bình luận hoặc thanh toán. Khi đó hãy tắt tùy chọn này, hoặc thêm tên miền của dịch vụ vào danh sách không bị lọc bên dưới.", "This can break embedded sign-ins, comment boxes or payment frames. If it does, turn it off, or add the service's domain to the never-filtered list below."),
        ["settings.https"] = ("HTTPS", "HTTPS"),
        ["settings.filterhttps"] = ("Lọc trang HTTPS (cần chứng chỉ Pluton Shield)", "Filter HTTPS pages (needs the Pluton Shield certificate)"),
        ["settings.excluded"] = ("Trang không bị lọc (mỗi dòng một tên miền, ví dụ: ngan-hang.vn)", "Sites that are never filtered (one host per line, e.g. mybank.com)"),
        ["settings.network"] = ("Mạng", "Network"),
        ["settings.port"] = ("Cổng proxy cục bộ", "Local proxy port"),
        ["settings.save"] = ("Lưu cài đặt", "Save settings"),
        ["settings.saved"] = ("Đã lưu lúc {0}", "Saved at {0}"),
        ["settings.version"] = ("Phiên bản {0}", "Version {0}"),
        ["settings.update.check"] = ("Kiểm tra cập nhật", "Check for updates"),
        ["settings.update.checking"] = ("Đang kiểm tra…", "Checking…"),
        ["settings.update.uptodate"] = ("Bạn đang dùng bản mới nhất. Kiểm tra lúc {0}.", "You have the latest version. Checked at {0}."),
        ["settings.update.found"] = ("Có bản mới: {0}.", "A new version is available: {0}."),
        ["settings.update.view"] = ("Xem và cập nhật", "View and update"),
        ["settings.update.fail"] = ("Không kiểm tra được: {0}", "Could not check: {0}"),
        ["settings.github"] = ("Mở dự án trên GitHub", "Open the project on GitHub"),
        ["settings.appautoupdate"] = ("Tự kiểm tra và tải trước bản cập nhật của ứng dụng", "Automatically check for and download app updates"),
        ["settings.restart"] = ("Khởi động lại Pluton Shield", "Restart Pluton Shield"),
        ["settings.restart.hint"] = ("Thay đổi trong Cài đặt được lưu ngay khi bạn chọn. Nút này đóng và mở lại ứng dụng; bảo vệ tự bật lại nếu đang bật.", "Changes in Settings are saved as soon as you make them. This button closes and reopens the app; protection comes back on by itself if it was on."),
        ["settings.dns"] = ("DNS cho cả máy", "DNS for the whole computer"),
        ["settings.dns.server"] = ("Máy chủ DNS lọc", "Filtering DNS server"),
        ["settings.dns.off"] = ("Tắt (giữ DNS của bạn)", "Off (keep your own DNS)"),
        ["settings.dns.quad9"] = ("Quad9: chặn mã độc và lừa đảo", "Quad9: blocks malware and phishing"),
        ["settings.dns.adguard"] = ("AdGuard DNS: chặn thêm quảng cáo và theo dõi", "AdGuard DNS: also blocks ads and trackers"),
        ["settings.dns.hint"] = ("Áp dụng cho mọi chương trình, kể cả chương trình không đi qua Pluton Shield hay được bạn bỏ qua. Windows sẽ hỏi quyền quản trị. Tên miền bạn truy cập được gửi đến nhà cung cấp DNS đã chọn. Quad9 không chặn quảng cáo. Cài đặt này vẫn còn khi tắt bảo vệ hoặc đóng ứng dụng; nếu mạng không vào được (Wi-Fi có trang đăng nhập, mạng công ty), hãy chọn Tắt.", "Applies to every program, including ones that do not go through Pluton Shield or that you have left alone. Windows will ask for administrator rights. The names of the sites you visit are sent to the DNS provider you choose. Quad9 does not block ads. The setting stays when protection is off or the app is closed; if a network will not work (Wi-Fi with a sign-in page, a company network), choose Off."),
        ["settings.dns.on"] = ("Đang dùng {0}.", "Using {0}."),
        ["settings.dns.overridden"] = ("Đã đặt {0}, nhưng máy đang dùng một máy chủ DNS khác (thường là do VPN hoặc cài đặt đã bị đổi tay). Chọn Tắt rồi chọn lại nếu muốn đặt lại.", "{0} is set, but another DNS server is in use (usually a VPN, or the setting was changed by hand). Choose Off and then choose it again to set it once more."),
        ["settings.dns.working"] = ("Đang đổi DNS…", "Changing the DNS setting…"),
        ["settings.dns.declined"] = ("Chưa đổi: bạn đã từ chối quyền quản trị.", "Not changed: administrator rights were refused."),
        ["settings.dns.noadapter"] = ("Chưa đổi: không tìm thấy card mạng nào.", "Not changed: no network adapter was found."),
        ["settings.dns.failed"] = ("Không đổi được DNS. Xem nhật ký để biết lý do.", "Could not change the DNS setting. The log says why."),
        ["settings.cert"] = ("Chứng chỉ", "Certificate"),
        ["settings.cert.none"] = ("Chưa tạo chứng chỉ. Nó sẽ được tạo khi bạn bật bảo vệ lần đầu.", "No certificate yet. It is created the first time you turn protection on."),
        ["settings.cert.trusted"] = ("Đã được Windows tin cậy · hết hạn {0}", "Trusted by Windows · expires {0}"),
        ["settings.cert.untrusted"] = ("CHƯA được tin cậy · hết hạn {0}", "NOT trusted · expires {0}"),
        ["settings.cert.install"] = ("Cài chứng chỉ", "Install certificate"),
        ["settings.cert.remove"] = ("Gỡ chứng chỉ", "Remove certificate"),
        ["settings.cert.folder"] = ("Mở thư mục chứng chỉ", "Open certificate folder"),
        ["settings.cert.installfail"] = ("Không cài được: {0}", "Could not install: {0}"),
        ["settings.cert.removefail"] = ("Không gỡ được: {0}", "Could not remove: {0}"),
        ["settings.cert.folderfail"] = ("Không mở được thư mục: {0}", "Could not open the folder: {0}"),
        ["settings.cert.firefox"] = ("Chrome, Edge và Firefox (từ bản 120) đều dùng chứng chỉ đã cài vào Windows, bạn không cần nhập tay. Nếu Firefox đang mở lúc cài, hãy đóng hết cửa sổ rồi mở lại.", "Chrome, Edge and Firefox (120 and later) all use the certificate installed in Windows, so there is nothing to import by hand. If Firefox was open while installing, close all its windows and open it again."),
        ["settings.cert.firefox.off"] = ("Firefox đang tắt việc tin chứng chỉ của Windows ở {0} hồ sơ, nên các trang HTTPS sẽ báo lỗi chứng chỉ.", "Trust in Windows certificates is turned off in {0} Firefox profile(s), so HTTPS pages will show certificate errors."),
        ["settings.cert.firefox.on"] = ("Bật lại cho Firefox", "Turn it on in Firefox"),
        ["settings.cert.firefox.done"] = ("Đã bật. Đóng hết cửa sổ Firefox rồi mở lại. Tùy chọn này được giữ bật cho đến khi bạn gỡ chứng chỉ hoặc gỡ Pluton Shield.", "Turned on. Close all Firefox windows and open it again. It stays on until you remove the certificate or uninstall Pluton Shield."),
        ["settings.cert.firefox.fail"] = ("Không ghi được vào hồ sơ Firefox. Hãy đặt security.enterprise_roots.enabled thành true trong about:config.", "Could not write to the Firefox profile. Set security.enterprise_roots.enabled to true in about:config."),
        ["settings.trouble"] = ("Khắc phục sự cố", "Troubleshooting"),
        ["settings.resetproxy"] = ("Trả lại cài đặt proxy của Windows", "Restore the Windows proxy setting"),
        ["settings.diag.copy"] = ("Sao chép báo cáo chẩn đoán", "Copy diagnostics report"),
        ["settings.diag.folder"] = ("Mở thư mục nhật ký", "Open the log folder"),
        ["settings.diag.copied"] = ("Đã sao chép. Báo cáo không chứa mật khẩu hay luật riêng của bạn, nhưng hãy đọc lại trước khi gửi cho ai.", "Copied. The report holds no passwords and none of your own rules, but read it before you send it to anyone."),
        ["settings.diag.fail"] = ("Không làm được: {0}", "Could not do that: {0}"),
        ["settings.resetdone"] = ("Đã trả lại cài đặt proxy. Bảo vệ đang tắt.", "Proxy setting restored. Protection is off."),

        ["tray.open"] = ("Mở Pluton Shield", "Open Pluton Shield"),
        ["tray.pause"] = ("Tắt bảo vệ", "Turn protection off"),
        ["tray.resume"] = ("Bật bảo vệ", "Turn protection on"),
        ["tray.update"] = ("Cập nhật bộ lọc", "Update filters"),
        ["tray.quit"] = ("Thoát Pluton Shield", "Quit Pluton Shield"),
        ["tray.tip.on"] = ("Pluton Shield — đang bảo vệ", "Pluton Shield — protecting"),
        ["tray.tip.off"] = ("Pluton Shield — đã tắt", "Pluton Shield — off"),
    };

    private static string _language = "en";

    /// <summary>"vi" or "en".</summary>
    public static string Language
    {
        get => _language;
        set
        {
            var v = value == "vi" ? "vi" : "en";
            if (v == _language) return;
            _language = v;
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }

    public static event EventHandler? Changed;

    /// <summary>Culture for dates and numbers shown in the window (follows the language in use).</summary>
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(_language == "vi" ? "vi-VN" : "en-US");

    public static string T(string key)
    {
        if (!Texts.TryGetValue(key, out var t)) return key;
        return _language == "vi" ? t.vi : t.en;
    }

    public static string T(string key, params object[] args) =>
        string.Format(Culture, T(key), args);

    private static readonly Regex DownloadFile = new(@"^Downloading (.+) \((\d+)/(\d+)\)\.\.\.$", RegexOptions.Compiled);

    /// <summary>The progress lines of the filter updater come in English from the core; this shows them in the chosen language.</summary>
    public static string Progress(string coreMessage)
    {
        if (coreMessage == "Downloading manifest.json...") return T("progress.manifest");
        var m = DownloadFile.Match(coreMessage);
        return m.Success ? T("progress.file", m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value) : coreMessage;
    }
}
