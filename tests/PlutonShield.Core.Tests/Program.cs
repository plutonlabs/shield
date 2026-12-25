// Plain console test runner (no test framework needed): dotnet run --project tests/PlutonShield.Core.Tests
using PlutonShield.Core.Network;
using System.Text;
using System.Text.Json;
using PlutonShield.Core.Filters;
using PlutonShield.Core.Install;
using PlutonShield.Core.Proxy;
using PlutonShield.Core.Security;
using PlutonShield.Core.Settings;
using PlutonShield.Core.Stats;
int fail = 0;

void Eq<T>(T exp, T act, string name){ if(!EqualityComparer<T>.Default.Equals(exp,act)){fail++;Console.WriteLine($"FAIL {name}: expected [{exp}] got [{act}]");} else Console.WriteLine($"ok   {name}"); }
Func<Dictionary<string,string>,Func<string,string?>> H = d => k => d.TryGetValue(k,out var v)?v:null;
Eq("script", RequestClassifier.Classify("https://a.com/x", H(new(){["Sec-Fetch-Dest"]="script"})), "dest script");
Eq("xmlhttprequest", RequestClassifier.Classify("https://a.com/x", H(new(){["Sec-Fetch-Dest"]="empty",["Sec-Fetch-Mode"]="cors"})), "dest empty");
Eq("subdocument", RequestClassifier.Classify("https://a.com/x", H(new(){["Sec-Fetch-Dest"]="iframe"})), "iframe");
Eq("document", RequestClassifier.Classify("https://a.com/x", H(new(){["Sec-Fetch-Mode"]="navigate"})), "navigate");
Eq("websocket", RequestClassifier.Classify("https://a.com/x", H(new(){["Upgrade"]="WebSocket"})), "ws");
Eq("image", RequestClassifier.Classify("https://a.com/p.PNG?x=1.js", H(new())), "ext image");
Eq("script", RequestClassifier.Classify("https://a.com/p.js#a.png", H(new())), "ext js");
Eq("document", RequestClassifier.Classify("https://a.com/x", H(new(){["Accept"]="text/html,application/xhtml"})), "accept html");
Eq("other", RequestClassifier.Classify("https://a.com/x", H(new())), "other");
Eq("https://r.com/p", RequestClassifier.SourceUrl("https://a.com/x","script",H(new(){["Referer"]="https://r.com/p"})), "referer");
Eq("https://o.com", RequestClassifier.SourceUrl("https://a.com/x","script",H(new(){["Origin"]="https://o.com"})), "origin");
Eq("https://a.com/x", RequestClassifier.SourceUrl("https://a.com/x","document",H(new())), "self source");
var ex = new[]{"example.org","*.bank.com"};
Eq(true, HostRules.ShouldDecrypt("www.news.com", ex), "decrypt news");
Eq(false, HostRules.ShouldDecrypt("sub.example.org:443", ex), "excl example");
Eq(false, HostRules.ShouldDecrypt("bank.com", ex), "excl wildcard apex");
Eq(false, HostRules.ShouldDecrypt("notbank.com.evil", new[]{"bank.com"}) ? false:true, "no false suffix"); // evil.com not excluded → decrypt true → expression false==false? 
Eq(true, HostRules.ShouldDecrypt("notbank.com", new[]{"bank.com"}), "notbank not matched");
Eq(false, HostRules.ShouldDecrypt("192.168.1.1", ex), "ip");
Eq(false, HostRules.ShouldDecrypt("localhost", ex), "localhost");
Eq(false, HostRules.ShouldDecrypt("[::1]:443", ex), "ipv6");
Eq("a.com", HostRules.HostOf("https://A.com:8443/x"), "hostof");
var n = "N0nce";
Eq("script-src 'self' 'nonce-N0nce'; img-src *", CspNonce.AddNonce("script-src 'self'; img-src *", n).Replace("; ","; ").Trim().Replace(" ;",";").Replace("  "," ").Replace("script-src","script-src").TrimStart(), "csp add");
Eq("script-src 'unsafe-inline'", CspNonce.AddNonce("script-src 'unsafe-inline'", n).Trim(), "csp unsafe-inline untouched");
Console.WriteLine(CspNonce.AddNonce("default-src 'none'; script-src 'sha256-abc' 'unsafe-inline' 'strict-dynamic'; style-src 'self'", n));
var html = "<!DOCTYPE html><html><HEADER>x</HEADER><head lang=x><title>t</title></head><body></body></html>";
var o = HtmlInjector.Inject(html, "a{display:none!important}", "alert(1)</script>", n);
Console.WriteLine(o);
Eq(true, o.Contains("<head lang=x><style nonce=\"N0nce\">"), "inject after head");
Eq(true, o.Contains("<\\/script>"), "script escaped");
Eq("<p>x</p>", HtmlInjector.Inject("<p>x</p>","","",n), "nothing to inject");
Eq(true, HtmlInjector.Inject("<p>x</p>","a{}","",n).StartsWith("<style"), "fragment prepend");
Eq(true, HtmlInjector.Inject("<!doctype html><p>x</p>","a{}","",n).StartsWith("<!doctype html><style"), "after doctype");
Eq("a{display:none!important}\n", HtmlInjector.BuildHideCss(new[]{"a","b{x}","</style>"}).Replace("b{x}",""), "hide css filter");
Eq(true, DataUrl.TryParse("data:text/javascript;base64,KGZ1bmN0aW9uKCl7fSkoKQ==", out var p) && p.ContentType=="text/javascript" && p.Body.Length==16, "dataurl b64");
Eq(true, DataUrl.TryParse("data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7", out var g) && g.Body.Length==42, "dataurl gif");
Eq(true, DataUrl.TryParse("data:text/plain,hi%20there", out var t) && System.Text.Encoding.UTF8.GetString(t.Body)=="hi there", "dataurl plain");
Eq(false, DataUrl.TryParse("http://x", out _), "not data");
var raw = System.Text.Encoding.GetEncoding("iso-8859-1").GetBytes("<html><head><title>caf\u00e9</title></head><body>\u00e9</body></html>");
var ob = HtmlInjector.Inject(raw, "a{display:none}", "", n)!;
Eq(raw.Length + System.Text.Encoding.UTF8.GetByteCount(HtmlInjector.BuildBlock("a{display:none}","",n)), ob.Length, "bytes len");
var tail = System.Text.Encoding.Latin1.GetString(ob);
Eq(true, tail.Contains("<head><style nonce=") && tail.Contains("<title>caf\u00e9</title>"), "bytes untouched text");
Eq(true, HtmlInjector.Inject(new byte[]{0xFF,0xFE,0x3C,0},"a{}","",n) is null, "utf16 refused");

// ---- manifest ----
var sample = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "data", "manifest.sample.json"));
var mf = FilterManifest.Parse(sample); mf.Validate();
Eq(1, mf.Schema, "manifest schema");
Eq(true, mf.Files.Count > 0 && mf.NetworkRules > 0, "manifest files+rules");
string Mut(Func<JsonElement, string> f) { using var d = JsonDocument.Parse(sample); return f(d.RootElement); }
bool Rejects(string json) { try { FilterManifest.Parse(Encoding.UTF8.GetBytes(json)).Validate(); return false; } catch (Exception) { return true; } }
Eq(true, Rejects("{\"schema\":2,\"version\":\"1\",\"files\":[]}"), "manifest rejects schema 2");
Eq(true, Rejects("not json"), "manifest rejects garbage");
var text = Encoding.UTF8.GetString(sample);
Eq(true, Rejects(text.Replace("\"schema\": 1", "\"schema\": 9").Replace("\"schema\":1", "\"schema\":9")), "manifest rejects other schema");
var firstName = mf.Files[0].Name;
Eq(true, Rejects(text.Replace("\"" + firstName + "\"", "\"../evil.txt\"")), "manifest rejects path traversal");
Eq(true, Rejects(text.Replace(mf.Files[0].Sha256, "abc")), "manifest rejects short sha256");

// ---- settings ----
var st = new AppSettings { Port = 80, UpdateIntervalHours = 0, FiltersBaseUrl = "http://evil.example/x", ExcludedHosts = new() { "B.com", "b.com", " ", "*.C.com" } };
st.Normalize();
Eq(true, st.Port >= 1024, "port clamped");
Eq(6, st.UpdateIntervalHours, "interval default");
Eq(true, st.FiltersBaseUrl.StartsWith("https://") && st.FiltersBaseUrl.EndsWith("/"), "base url https");
Eq(2, st.ExcludedHosts.Count, "hosts dedup");

// ---- secret store ----
var sec = SecretStore.NewSecret();
Eq(sec, SecretStore.Unprotect(SecretStore.Protect(sec)), "secret roundtrip");
Eq(true, SecretStore.Unprotect("garbage") is null && SecretStore.Unprotect(null) is null, "secret bad input");

// ---- system proxy recognition ----
Eq(true, SystemProxy.LooksLikeOurs("127.0.0.1:8877"), "proxy ours simple");
Eq(true, SystemProxy.LooksLikeOurs("http=127.0.0.1:8877;https=127.0.0.1:8877"), "proxy ours per-protocol");
Eq(false, SystemProxy.LooksLikeOurs("proxy.corp:8080"), "proxy not ours");
Eq(false, SystemProxy.LooksLikeOurs("192.168.1.1:127"), "proxy not ours 2");

// ---- popup detection ----
string pop(Dictionary<string,string> h, string url="https://ads.example/x", string m="GET") => PopupDetector.TryGetOpener(url, m, H(h), out var o) ? o : "NO";
Eq("https://news.example/a", pop(new(){["Sec-Fetch-Dest"]="document",["Sec-Fetch-Mode"]="navigate",["Sec-Fetch-Site"]="cross-site",["Referer"]="https://news.example/a"}), "popup cross-site with referer");
Eq("https://ads.example/x", pop(new(){["Sec-Fetch-Dest"]="document",["Sec-Fetch-Site"]="cross-site"}), "popup cross-site no referer -> self");
Eq("NO", pop(new(){["Sec-Fetch-Dest"]="document",["Sec-Fetch-Site"]="same-site",["Referer"]="https://a.ads.example/"}), "same-site is not popup");
Eq("NO", pop(new(){["Sec-Fetch-Dest"]="document",["Sec-Fetch-Site"]="none"}), "typed address is not popup");
Eq("NO", pop(new(){["Sec-Fetch-Dest"]="iframe",["Sec-Fetch-Site"]="cross-site"}), "iframe is not popup");
Eq("NO", pop(new(){["Sec-Fetch-Dest"]="script",["Sec-Fetch-Site"]="cross-site"}), "script is not popup");
Eq("NO", pop(new(){["Sec-Fetch-Dest"]="document",["Sec-Fetch-Site"]="cross-site"}, m:"POST"), "POST is not popup");
Eq("https://news.example/", pop(new(){["Accept"]="text/html",["Referer"]="https://news.example/"}), "old browser: referer differs");
Eq("NO", pop(new(){["Accept"]="text/html",["Referer"]="https://www.ads.example/p"}), "old browser: same site");
Eq("NO", pop(new(){["Accept"]="text/html"}), "old browser: no referer");
Eq(true, HostRules.IsExcluded("sub.good.com", new[]{"good.com"}) && !HostRules.IsExcluded("good.org", new[]{"good.com"}), "IsExcluded");

// ---- cosmetic builder ----
var cj = """{"hide_selectors":[".a","b{x}"],"procedural_actions":["{\"selector\":[{\"type\":\"css-selector\",\"arg\":\".p1\"}]}","{\"selector\":[{\"type\":\"css-selector\",\"arg\":\".p2\"}],\"action\":{\"type\":\"style\",\"arg\":\"margin: 0 !important\"}}","{\"selector\":[{\"type\":\"css-selector\",\"arg\":\".p3\"},{\"type\":\"has-text\",\"arg\":\"</script><b>x\"}]}","{\"selector\":[{\"type\":\"css-selector\",\"arg\":\".p4\"}],\"action\":{\"type\":\"remove\"}}","not json"],"exceptions":[".ex"],"injected_script":"window.__s=1;","generichide":false}""";
var ep = CosmeticBuilder.EndpointFor("https://a.com/");
var pl = CosmeticBuilder.Build(cj, "N0nce", ep);
Eq("https://plutonshield.invalid/__ns/hidden", ep, "endpoint https");
Eq("http://plutonshield.invalid/__ns/hidden", CosmeticBuilder.EndpointFor("http://a.com/"), "endpoint http");
Eq(true, pl.Css.Contains(".a{display:none!important}") && !pl.Css.Contains("b{x}"), "css hide selectors");
Eq(true, pl.Css.Contains(".p1{display:none!important}") && pl.Css.Contains(".p2{margin: 0 !important}"), "pure-css procedural -> css");
Eq(2, pl.ProceduralRules, "js rules = has-text + remove");
Eq(2, pl.Scripts.Count, "scriptlet + runtime");
Eq("window.__s=1;", pl.Scripts[0], "scriptlet first");
Eq(true, pl.Scripts[1].Contains("\"endpoint\":\"https://plutonshield.invalid/__ns/hidden\"") && pl.Scripts[1].Contains("\"generic\":true"), "runtime config");
Eq(false, pl.Scripts[1].Contains("</script"), "no closing script tag leaks from rule text");
var block = HtmlInjector.BuildBlock(pl.Css, pl.Scripts, "N0nce");
Eq(2, System.Text.RegularExpressions.Regex.Matches(block, "<script nonce").Count, "one tag per script");
var gh = CosmeticBuilder.Build("""{"hide_selectors":[],"procedural_actions":[],"exceptions":[],"injected_script":"","generichide":true}""", "n", ep);
Eq(true, gh.IsEmpty, "generichide + no rules -> nothing");
var onlyGeneric = CosmeticBuilder.Build("""{"hide_selectors":[],"procedural_actions":[],"exceptions":[],"injected_script":"","generichide":false}""", "n", ep);
Eq(true, onlyGeneric.Scripts.Count == 1 && onlyGeneric.Generic, "generic only -> runtime only");
Eq(true, CosmeticBuilder.Build("", "n", ep).IsEmpty && CosmeticBuilder.Build(null, "n", ep).IsEmpty, "empty json");

var hr = CosmeticBuilder.ParseHiddenRequest("""{"classes":["a","b",1,""],"ids":["x"],"exceptions":[".e"]}""");
Eq("[\"a\",\"b\"]", hr?.Classes, "hidden request classes");
Eq("[\"x\"]", hr?.Ids, "hidden request ids");
Eq(true, CosmeticBuilder.ParseHiddenRequest("nope") is null && CosmeticBuilder.ParseHiddenRequest("[1]") is null, "hidden request bad");
Eq("[\"x\"]", CosmeticBuilder.ParseHiddenRequest("{\"classes\":[\"" + new string('z', 201) + "\",\"x\"]}")?.Classes, "long names dropped");

// ---- csp connect ----
var origin = "https://plutonshield.invalid";
Eq("default-src 'self' https://plutonshield.invalid", CspNonce.AllowConnect("default-src 'self'", origin), "connect via default-src");
Eq("connect-src 'self' https://plutonshield.invalid; img-src *", CspNonce.AllowConnect("connect-src 'self'; img-src *", origin).Replace(";  ", "; "), "connect-src");
Eq("img-src *", CspNonce.AllowConnect("img-src *", origin), "no connect/default: unchanged");
Eq("connect-src *", CspNonce.AllowConnect("connect-src *", origin), "wildcard unchanged");
Eq(true, CspNonce.AllowConnect("connect-src 'none'", origin).Contains(origin) && !CspNonce.AllowConnect("connect-src 'none'", origin).Contains("'none'"), "none replaced");

// ---- custom filters ----
var cm = FilterManifest.Parse(Encoding.UTF8.GetBytes(ComposedRelease.ComposeManifestForTest(sample, "||x.example^\n")));
Eq(true, cm.Files.Any(f => f.Name == "custom.txt"), "composed manifest lists custom.txt");
var tmpRel = Path.Combine(Path.GetTempPath(), "ns-rel-" + Guid.NewGuid().ToString("N")[..6]);
Directory.CreateDirectory(tmpRel);
File.WriteAllBytes(Path.Combine(tmpRel, "manifest.json"), sample);
File.WriteAllText(Path.Combine(tmpRel, "a.txt"), "a");
var comp = Path.Combine(tmpRel, "..", "ns-comp-" + Guid.NewGuid().ToString("N")[..6]);
Eq(tmpRel, ComposedRelease.Build(tmpRel, "   \n", comp), "no custom rules -> same dir");
var d1 = ComposedRelease.Build(tmpRel, "||x.example^\r\n", comp);
Eq(true, File.Exists(Path.Combine(d1, "a.txt")) && File.ReadAllText(Path.Combine(d1, "custom.txt")) == "||x.example^\n", "composed dir content");
Eq(d1, ComposedRelease.Build(tmpRel, "||x.example^\n", comp), "same rules -> same dir (reused)");
var d2 = ComposedRelease.Build(tmpRel, "||y.example^\n", comp);
Eq(true, d1 != d2 && !Directory.Exists(d1) && Directory.Exists(d2), "changed rules -> new dir, old pruned");
Eq(true, File.ReadAllBytes(Path.Combine(tmpRel, "manifest.json")).SequenceEqual(sample), "release manifest untouched");
var st2 = new AppSettings { CustomFilters = "a\r\nb" + new string('x', 300000) };
st2.Normalize();
Eq(true, st2.CustomFilters.StartsWith("a\nb") && st2.CustomFilters.Length == AppSettings.MaxCustomFiltersLength, "custom filters normalized+capped");
Eq("", new AppSettings { Language = "fr" }.Also(x => x.Normalize()).Language, "language normalized");
// ---- policy in a <meta> tag ----
Func<string, string> addN = pol => CspNonce.AllowConnect(CspNonce.AddNonce(pol, "N1"), "https://plutonshield.invalid");
var m1 = HtmlInjector.PatchMetaCsp("<head><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'self'; script-src 'self'\"><title>x</title>", addN);
Eq(true, m1.Contains("script-src 'self' 'nonce-N1'") && m1.Contains("default-src 'self' 'nonce-N1' https://plutonshield.invalid") && m1.EndsWith("<title>x</title>"), "meta csp patched (double quotes)");
var m2 = HtmlInjector.PatchMetaCsp("<META CONTENT='default-src &#39;self&#39; &amp; x' HTTP-EQUIV=content-security-policy>", addN);
Eq("<META CONTENT='default-src &#39;self&#39; &amp; x &#39;nonce-N1&#39; https://plutonshield.invalid' HTTP-EQUIV=content-security-policy>", m2, "meta csp patched (single quotes, entities, odd order)");
var plainMeta = "<meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><meta http-equiv=\"refresh\" content=\"5\">";
Eq(true, ReferenceEquals(plainMeta, HtmlInjector.PatchMetaCsp(plainMeta, addN)), "other meta tags untouched");
var far = new string(' ', 200000) + "<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'self'\">";
Eq(true, ReferenceEquals(far, HtmlInjector.PatchMetaCsp(far, addN)), "meta far from the start ignored");
Eq("<p>no meta</p>", HtmlInjector.PatchMetaCsp("<p>no meta</p>", addN), "no meta");
var twoMeta = HtmlInjector.PatchMetaCsp("<meta http-equiv=\"content-security-policy\" content=\"script-src 'self'\"><meta http-equiv=\"Content-Security-Policy\" content=\"style-src 'self'\">", addN);
Eq(true, twoMeta.Contains("script-src 'self' 'nonce-N1'") && twoMeta.Contains("style-src 'self' 'nonce-N1'"), "two meta policies");
var withMeta = System.Text.Encoding.UTF8.GetBytes("<!doctype html><html><head><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'\"><title>Tiêu đề</title></head><body>xin chào</body></html>");
var outMeta = HtmlInjector.Inject(withMeta, "a{display:none}", new[] { "1+1" }, "N1", addN)!;
var outText = System.Text.Encoding.UTF8.GetString(outMeta);
Eq(true, outText.Contains("'nonce-N1' https://plutonshield.invalid\"") && outText.Contains("Tiêu đề") && outText.Contains("xin chào") && outText.Contains("<head><style nonce=\"N1\">"), "bytes: meta patched, page text and block intact");
var noMetaOut = HtmlInjector.Inject(System.Text.Encoding.UTF8.GetBytes("<head><title>Tiêu đề</title></head>"), "a{}", new[] { "x" }, "N1", addN)!;
Eq(true, System.Text.Encoding.UTF8.GetString(noMetaOut).Contains("Tiêu đề"), "bytes: utf-8 text survives without a meta policy");

// ---- pages in two languages ----
var bp = PageText.BlockedPage("https://evil.example/<script>alert(1)</script>", "en");
Eq(true, bp.Contains("lang=\"en\"") && bp.Contains("This page was blocked") && !bp.Contains("<script>alert"), "blocked page en, url encoded");
Eq(true, PageText.BlockedPage("https://a.example/", "vi").Contains("Trang này đã bị chặn"), "blocked page vi");
Eq(true, PageText.BlockedPage("https://a.example/" + new string('a', 500), "en").Length < 3000, "blocked page url shortened");
var pp = PageText.PopupPage("https://pop.example/", "en");
Eq(true, pp.Contains("Pop-up blocked by PlutonShield") && pp.Contains("window.close()"), "popup page en");
Eq(true, PageText.PopupPage("https://pop.example/", "vi").Contains("Đã chặn popup"), "popup page vi");
Eq("vi", new AppSettings { Language = "vi" }.EffectiveLanguage, "language vi");
Eq("en", new AppSettings { Language = "en" }.EffectiveLanguage, "language en");
Eq(true, new AppSettings().EffectiveLanguage is "vi" or "en", "language auto");

// ---- window texts ----
var texts = (System.Collections.IDictionary)typeof(PlutonShield.App.Loc).GetField("Texts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
var badTexts = new List<string>();
foreach (System.Collections.DictionaryEntry de in texts)
{
    var (vi, en) = ((string, string))de.Value!;
    var ph = new Func<string, string>(t => string.Join(",", System.Text.RegularExpressions.Regex.Matches(t, @"\{\d+\}").Select(m => m.Value).OrderBy(x => x)));
    if (string.IsNullOrWhiteSpace(vi) || string.IsNullOrWhiteSpace(en) || ph(vi) != ph(en)) badTexts.Add((string)de.Key);
}
Eq("", string.Join(" ", badTexts), "every text has vi+en with same placeholders");
PlutonShield.App.Loc.Language = "vi";
Eq("Bộ lọc", PlutonShield.App.Loc.T("nav.filters"), "Loc vi");
PlutonShield.App.Loc.Language = "en";
Eq("Filters", PlutonShield.App.Loc.T("nav.filters"), "Loc en");
Eq("no.such.key", PlutonShield.App.Loc.T("no.such.key"), "Loc unknown key");
Eq("Version: 7", PlutonShield.App.Loc.T("filters.version", 7), "Loc format");
Eq("Downloading a.txt (2/5)...", PlutonShield.App.Loc.Progress("Downloading a.txt (2/5)..."), "progress en");
PlutonShield.App.Loc.Language = "vi";
Eq("Đang tải a.txt (2/5)...", PlutonShield.App.Loc.Progress("Downloading a.txt (2/5)..."), "progress vi");
Eq("Đang tải manifest.json...", PlutonShield.App.Loc.Progress("Downloading manifest.json..."), "progress manifest vi");
Eq("something else", PlutonShield.App.Loc.Progress("something else"), "progress passthrough");
var langChanged = 0;
EventHandler onLang = (_, _) => langChanged++;
PlutonShield.App.Loc.Changed += onLang;
PlutonShield.App.Loc.Language = "vi"; PlutonShield.App.Loc.Language = "en"; PlutonShield.App.Loc.Language = "en";
PlutonShield.App.Loc.Changed -= onLang;
Eq(1, langChanged, "Loc.Changed only on a real change");

// ---- filter lists: groups, names, choice ----
{
    FilterFile F(string name, string title, string role = "network") => new() { Name = name, Kind = "list", Title = title, Role = role };
    Eq("ABPVN List (VN)", FilterCatalog.DisplayTitle(F("vie-1.txt", "\U0001F1FB\U0001F1F3vn: ABPVN List [VIE-1]")), "list title: flag and id dropped, country kept");
    Eq("RU AdList (RU, UA, UZ, KZ)", FilterCatalog.DisplayTitle(F("rus-0.txt", "\U0001F1F7\U0001F1FAru \U0001F1FA\U0001F1E6ua \U0001F1FA\U0001F1FFuz \U0001F1F0\U0001F1FFkz: RU AdList [RUS-0]")), "list title: several countries");
    Eq("EasyList", FilterCatalog.DisplayTitle(F("easylist.txt", "EasyList [easylist]")), "list title: id dropped");
    Eq("uBlock filters \u2013 Resource abuse", FilterCatalog.DisplayTitle(F("ubo.txt", "uBlock filters \u2013 Resource abuse")), "list title without id unchanged");
    Eq("x.txt", FilterCatalog.DisplayTitle(F("x.txt", "")), "list title falls back to the file name");
    Eq("Note: keep [this] part", FilterCatalog.DisplayTitle(F("n.txt", "Note: keep [this] part")), "brackets inside are kept; a colon is not a country");
    Eq(FilterCategory.Regional, FilterCatalog.CategoryOf(F("pol-3.txt", "\U0001F1F5\U0001F1F1pl: CERT.PL's Warning List [POL-3]")), "category: flag -> regional");
    Eq(FilterCategory.System, FilterCatalog.CategoryOf(F("popups.txt", "Popup rules", "popup")), "category: popup role -> system");
    Eq(FilterCategory.System, FilterCatalog.CategoryOf(F("documents.txt", "Page rules", "document")), "category: document role -> system");
    Eq(FilterCategory.Ads, FilterCatalog.CategoryOf(F("easylist.txt", "EasyList")), "category: easylist -> ads");
    Eq(FilterCategory.Privacy, FilterCatalog.CategoryOf(F("easyprivacy.txt", "EasyPrivacy")), "category: easyprivacy -> privacy");
    Eq(FilterCategory.Security, FilterCatalog.CategoryOf(F("urlhaus-1.txt", "Malicious URLs")), "category: urlhaus -> security");
    Eq(FilterCategory.Annoyances, FilterCatalog.CategoryOf(F("fanboy-cookiemonster.txt", "Cookie Notices")), "category: cookies -> annoyances");
    Eq(FilterCategory.Fixes, FilterCatalog.CategoryOf(F("ublock-unbreak.txt", "Unbreak")), "category: unbreak -> fixes");
    Eq(FilterCategory.Other, FilterCatalog.CategoryOf(F("something-new.txt", "A list nobody has heard of")), "category: unknown -> other");
    var vie = F("vie-1.txt", "\U0001F1FB\U0001F1F3vn: ABPVN List [VIE-1]");
    Eq(true, FilterCatalog.Matches(vie, "") && FilterCatalog.Matches(vie, "vn abpvn") && FilterCatalog.Matches(vie, "VIE-1") && !FilterCatalog.Matches(vie, "easylist"), "search: name, country, file name, all words");

    var man = FilterManifest.Parse(sample);
    var allLists = man.Files.Where(f => f.Kind == "list").Select(f => f.Name).ToList();
    var cAll = FilterCatalog.Count(man, null);
    Eq(allLists.Count, cAll.ListsOn, "count: everything on by default");
    var cOne = FilterCatalog.Count(man, new[] { allLists[0].ToUpperInvariant(), "nope.txt" });
    Eq(allLists.Count - 1, cOne.ListsOn, "count: one off (case does not matter, unknown names ignored)");
    Eq(cAll.NetworkRules - (man.Files.First(f => f.Name == allLists[0]).Rules?.Network ?? 0), cOne.NetworkRules, "count: rules of the list that is off are not counted");
    Eq(true, FilterCatalog.ListsOf(man).All(f => f.Kind == "list"), "lists of a release: no resources file");

    Eq("a.txt|b.txt", ComposedRelease.DisabledKey(new[] { " B.txt", "a.txt", "A.TXT", "" }), "choice key: trimmed, lower case, sorted, unique");
    Eq("", ComposedRelease.DisabledKey(null), "choice key: empty");

    var withOff = FilterManifest.Parse(Encoding.UTF8.GetBytes(ComposedRelease.ComposeManifestForTest(sample, "||x^\n", new[] { allLists[0], "resources.json" })));
    Eq(false, withOff.Files.Any(f => f.Name == allLists[0]), "composed manifest: the list that is off is gone");
    Eq(true, withOff.Files.Any(f => f.Name == "custom.txt") && withOff.Files.Any(f => f.Kind == "resources"), "composed manifest: custom rules and resources stay");
    Eq(man.Files.Count - 1 + 1, withOff.Files.Count, "composed manifest: only that list was removed (custom added)");
    Eq(true, man.Files.Any(f => f.Name == "resources.json" && f.Kind == "resources") ? withOff.Files.Any(f => f.Name == "resources.json") : true, "resources cannot be turned off");

    var comp2 = Path.Combine(tmpRel, "..", "ns-comp2-" + Guid.NewGuid().ToString("N")[..6]);
    Eq(tmpRel, ComposedRelease.Build(tmpRel, "", comp2, new[] { "nope.txt" }), "choice naming no list of the release -> release dir itself");
    var offDir = ComposedRelease.Build(tmpRel, "", comp2, new[] { allLists[0] });
    Eq(true, offDir != tmpRel && !FilterManifest.Parse(File.ReadAllBytes(Path.Combine(offDir, "manifest.json"))).Files.Any(f => f.Name == allLists[0]), "choice -> composed dir without that list");
    Eq(offDir, ComposedRelease.Build(tmpRel, "", comp2, new[] { allLists[0].ToUpperInvariant() }), "same choice -> same dir (reused)");
    Eq(true, !File.Exists(Path.Combine(offDir, "custom.txt")), "no custom rules -> no custom.txt");
    var offOther = ComposedRelease.Build(tmpRel, "", comp2, new[] { allLists[1] });
    Eq(true, offOther != offDir && !Directory.Exists(offDir), "another choice -> new dir, old pruned");

    var ds = new AppSettings { DisabledLists = new() { " easylist.txt ", "EasyList.txt", "../evil", "", "a b.txt", "ok-1.txt" } };
    ds.Normalize();
    Eq("easylist.txt,ok-1.txt", string.Join(",", ds.DisabledLists), "settings: lists trimmed, unique, unsafe names dropped");
    Eq("easylist.txt,ok-1.txt", string.Join(",", ds.Clone().DisabledLists), "settings: lists survive a copy");
    Eq(0, new AppSettings().DisabledLists.Count, "settings: nothing is off by default");
    var oldUrl = new AppSettings { FiltersBaseUrl = "https://github.com/neatbrowser/neat-filters/releases/latest/download/" };
    oldUrl.Normalize();
    Eq("https://github.com/plutonlabs/neat-filters/releases/latest/download/", oldUrl.FiltersBaseUrl, "settings: saved address with the old GitHub name is moved to the new one");
    Eq("https://example.org/f/", new AppSettings { FiltersBaseUrl = "https://example.org/f/" }.Also(x => x.Normalize()).FiltersBaseUrl, "settings: other addresses untouched");
}

// ---- filter modes: Standard, Aggressive, Custom ----
{
    FilterFile F(string name, string role = "network") => new() { Name = name, Kind = "list", Role = role };
    var man = new FilterManifest
    {
        Files = new() { F("easylist.txt"), F("vie-1.txt"), F("hagezi-pro.txt"), F("fanboy-cookiemonster.txt"), F("popups.txt", "popup"), F("documents.txt", "document"), new() { Name = "resources.json", Kind = "resources" } },
    };
    string Off(AppSettings s, FilterManifest? m = null) => string.Join(",", FilterProfiles.DisabledFor(s, m ?? man).Order(StringComparer.Ordinal));
    AppSettings Fresh() { var s = new AppSettings(); s.Normalize(); return s; }

    var std = Fresh();
    Eq("standard", std.FilterMode, "mode: a new install is Standard");
    Eq("fanboy-cookiemonster.txt,hagezi-pro.txt", Off(std), "standard: only the named lists and the system lists are on");

    var later = new FilterManifest { Files = man.Files.Append(F("brand-new.txt")).ToList() };
    Eq(true, Off(std, later).Contains("brand-new.txt"), "standard: a list of a later release stays off");

    var other = new FilterManifest { Files = new() { F("mine-1.txt"), F("mine-2.txt") } };
    Eq("", Off(std, other), "standard: filters with other names altogether are all left on");

    var oldOff = new AppSettings { DisabledLists = new() { "vie-1.txt" } };
    oldOff.Normalize();
    Eq("custom", oldOff.FilterMode, "mode: old settings with lists off become Custom");
    Eq("vie-1.txt", Off(oldOff), "custom: the old choice is what is off");
    Eq("standard", JsonSerializer.Deserialize<AppSettings>("{\"DisabledLists\":[]}")!.Also(x => x.Normalize()).FilterMode, "mode: old settings with nothing off become Standard");
    Eq("standard", new AppSettings { FilterMode = "nonsense" }.Also(x => x.Normalize()).FilterMode, "mode: an unknown value falls back");

    var ag = std.Clone();
    FilterProfiles.Select(ag, FilterMode.Aggressive, man);
    Eq("", Off(ag), "aggressive: nothing is off");
    Eq("", Off(ag, later), "aggressive: a list of a later release is on");

    var firstCustom = std.Clone();
    FilterProfiles.Select(firstCustom, FilterMode.Custom, man);
    Eq("custom", firstCustom.FilterMode, "first pick of Custom");
    Eq(Off(std), Off(firstCustom), "first pick of Custom changes nothing that is on");
    var noRelease = std.Clone();
    FilterProfiles.Select(noRelease, FilterMode.Custom, null);
    Eq("standard", noRelease.FilterMode, "Custom without a release and without a saved choice: unchanged");

    var hand = std.Clone();
    FilterProfiles.SetLists(hand, man, new[] { "easylist.txt" }, on: true);
    Eq("standard", hand.FilterMode, "switching on what is already on keeps the mode");
    FilterProfiles.SetLists(hand, man, new[] { "hagezi-pro.txt" }, on: true);
    Eq("custom", hand.FilterMode, "a switch by hand selects Custom");
    Eq("fanboy-cookiemonster.txt", Off(hand), "custom starts from what was on");

    FilterProfiles.Select(hand, FilterMode.Standard, man);
    Eq("fanboy-cookiemonster.txt,hagezi-pro.txt", Off(hand), "back to Standard");
    FilterProfiles.Select(hand, FilterMode.Aggressive, man);
    FilterProfiles.Select(hand, FilterMode.Custom, man);
    Eq("fanboy-cookiemonster.txt", Off(hand.Clone().Also(x => x.Normalize())), "Custom comes back as it was left");

    var allOn = hand.Clone();
    FilterProfiles.SetLists(allOn, man, new[] { "fanboy-cookiemonster.txt" }, on: true);
    FilterProfiles.Select(allOn, FilterMode.Standard, man);
    allOn.Normalize();
    FilterProfiles.Select(allOn, FilterMode.Custom, man);
    Eq("", Off(allOn), "a Custom choice with everything on is kept too");

    var fromAg = ag.Clone();
    FilterProfiles.SetLists(fromAg, man, new[] { "vie-1.txt" }, on: false);
    Eq("custom:vie-1.txt", fromAg.FilterMode + ":" + Off(fromAg), "a switch in Aggressive selects Custom");
}

// ---- filtering log: letting a domain or a site through ----
{
    var al = new AppSettings();
    Eq(false, AllowList.Allows(al, "ads.example.net", "news.test"), "allow: nothing is allowed at first");

    AllowList.AllowHost(al, "Ads.Example.NET");
    AllowList.AllowHost(al, "ads.example.net");
    Eq("ads.example.net", string.Join(",", al.AllowedHosts), "allow domain: lower case, once");
    Eq(true, AllowList.Allows(al, "ads.example.net", "news.test"), "allow domain: on any page");
    Eq(true, AllowList.Allows(al, "img.ads.example.net", "other.test"), "allow domain: subdomains too");
    Eq(false, AllowList.Allows(al, "example.net", "news.test"), "allow domain: not the parent domain");

    AllowList.AllowSite(al, "www.news.test");
    Eq("news.test", string.Join(",", al.AllowedSites), "allow site: www is the same site");
    Eq(true, AllowList.Allows(al, "tracker.other", "news.test"), "allow site: requests from its pages pass");
    Eq(true, AllowList.Allows(al, "tracker.other", "m.news.test"), "allow site: from its subdomains too");
    Eq(false, AllowList.Allows(al, "tracker.other", "shop.test"), "allow site: other sites stay filtered");
    Eq(false, AllowList.Allows(al, "tracker.other", ""), "allow site: unknown page");

    AllowList.AllowHost(al, "com");
    AllowList.AllowSite(al, "not a host");
    Eq("1/1", al.AllowedHosts.Count + "/" + al.AllowedSites.Count, "allow: a bare ending or junk is not saved");

    var saved = JsonSerializer.Deserialize<AppSettings>("{\"AllowedHosts\":[\" B.test \",\"a.test:443\",\"b.test\",null,\"x\"]}")!;
    saved.Normalize();
    Eq("a.test,b.test", string.Join(",", saved.AllowedHosts), "allow: saved values are cleaned");
    Eq(0, saved.AllowedSites.Count, "allow: old settings have no sites");

    var log = new StatsCollector(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json"));
    log.OnBlocked("ads.example.net", "script", "news.test");
    log.OnBlocked("news.test", "document", "news.test");
    log.OnBlocked("adult.test", "document", canAllow: false);
    var lines = log.Snapshot().Recent;
    Eq("|False", lines[0].Page + "|" + lines[0].CanAllow, "log: the adult filter cannot be lifted here");
    Eq("", lines[1].Page, "log: a page that is itself blocked has no other page");
    Eq("news.test|True", lines[2].Page + "|" + lines[2].CanAllow, "log: the page behind a request is kept");
}

// ---- tracking protection ----
{
    Func<string, string?> Sent(string? site, string? referer = null) => name => name == "Sec-Fetch-Site" ? site : name == "Referer" ? referer : null;

    Eq(true, TrackingProtection.IsThirdParty("script", Sent("cross-site")), "cookies: a script from another site");
    Eq(true, TrackingProtection.IsThirdParty("subdocument", Sent("Cross-Site")), "cookies: a frame of another site");
    Eq(false, TrackingProtection.IsThirdParty("document", Sent("cross-site")), "cookies: following a link keeps them");
    Eq(false, TrackingProtection.IsThirdParty("script", Sent("same-site")), "cookies: a subdomain is the same site");
    Eq(false, TrackingProtection.IsThirdParty("script", Sent("same-origin")), "cookies: the site itself");
    Eq(false, TrackingProtection.IsThirdParty("script", Sent(null)), "cookies: unknown (not a browser) is left alone");

    Eq("https://news.test/", TrackingProtection.TrimmedReferrer(Sent("cross-site", "https://news.test/a/b?q=secret")), "referrer: only the site");
    Eq("https://news.test:8443/", TrackingProtection.TrimmedReferrer(Sent("cross-site", "https://news.test:8443/a")), "referrer: the port stays");
    Eq("https://news.test/", TrackingProtection.TrimmedReferrer(Sent("cross-site", "https://me:pw@news.test/a")), "referrer: no password goes along");
    Eq(null, TrackingProtection.TrimmedReferrer(Sent("cross-site", "https://news.test/")), "referrer: already short");
    Eq(null, TrackingProtection.TrimmedReferrer(Sent("same-origin", "https://news.test/a")), "referrer: the site itself keeps it");
    Eq(null, TrackingProtection.TrimmedReferrer(Sent("cross-site")), "referrer: none stays none");
    Eq(null, TrackingProtection.TrimmedReferrer(Sent("cross-site", "android-app://x/y")), "referrer: other schemes are left alone");

    var fresh = new AppSettings();
    Eq("False|False", fresh.TrimReferrer + "|" + fresh.BlockThirdPartyCookies, "privacy options are off by default");
}

// ---- installer: asking a running copy to close ----
{
    var id = Guid.NewGuid().ToString("N");
    var mutexName = @"Local\PlutonShieldTest.Mutex." + id;

    Eq(false, InstanceControl.IsRunning(mutexName), "no copy running: IsRunning false");
    Eq(true, InstanceControl.RequestQuit(TimeSpan.FromMilliseconds(200), mutexName, () => true), "no copy running: quit request succeeds at once");

    // A stand-in for the app: holds the mutex and leaves, a little late like a real shutdown, once it is told to.
    var started = new ManualResetEventSlim(false);
    var told = new ManualResetEventSlim(false);
    var app = new Thread(() =>
    {
        using var mutex = new Mutex(true, mutexName);
        started.Set();
        told.Wait();
        Thread.Sleep(300);
    });
    app.Start();
    started.Wait();
    Eq(true, InstanceControl.IsRunning(mutexName), "copy running: IsRunning true");
    var signals = 0;
    // The first tries fail (its listener is not up yet), then it works: the request keeps trying and then stops asking.
    var ok = InstanceControl.RequestQuit(TimeSpan.FromSeconds(10), mutexName, () => { signals++; if (signals < 3) return false; told.Set(); return true; });
    Eq(true, ok, "copy running: quit request waits until it is gone");
    Eq(3, signals, "copy running: no more signals once one worked");
    app.Join();
    Eq(false, InstanceControl.IsRunning(mutexName), "after quit: IsRunning false");

    // A copy that never answers (an old version without the quit listener): the request gives up and says so.
    var stuckStarted = new ManualResetEventSlim(false);
    var stuckRelease = new ManualResetEventSlim(false);
    var stuck = new Thread(() => { using var mutex = new Mutex(true, mutexName); stuckStarted.Set(); stuckRelease.Wait(); });
    stuck.Start();
    stuckStarted.Wait();
    Eq(false, InstanceControl.RequestQuit(TimeSpan.FromMilliseconds(500), mutexName, () => false), "copy that never answers: request times out with false");
    stuckRelease.Set();
    stuck.Join();

    // Restart: the new copy waits until the old one has gone.
    var waitStarted = new ManualResetEventSlim(false);
    var closing = new Thread(() => { using var mutex = new Mutex(true, mutexName); waitStarted.Set(); Thread.Sleep(400); });
    closing.Start();
    waitStarted.Wait();
    Eq(true, InstanceControl.WaitUntilGone(TimeSpan.FromSeconds(10), mutexName), "WaitUntilGone returns once the old copy is gone");
    closing.Join();
    var holdStarted = new ManualResetEventSlim(false);
    var holdRelease = new ManualResetEventSlim(false);
    var holding = new Thread(() => { using var mutex = new Mutex(true, mutexName); holdStarted.Set(); holdRelease.Wait(); });
    holding.Start();
    holdStarted.Wait();
    Eq(false, InstanceControl.WaitUntilGone(TimeSpan.FromMilliseconds(300), mutexName), "WaitUntilGone gives up when the old copy stays");
    holdRelease.Set();
    holding.Join();
    Eq(true, InstanceControl.WaitUntilGone(TimeSpan.FromMilliseconds(300), mutexName), "WaitUntilGone returns at once when nothing runs");

    // The real thing (named events exist on Windows only): same stand-in, told through the named quit event.
    if (OperatingSystem.IsWindows())
    {
        var quitName = @"Local\PlutonShieldTest.Quit." + id;
        var winStarted = new ManualResetEventSlim(false);
        var winApp = new Thread(() =>
        {
            using var mutex = new Mutex(true, mutexName);
            using var quit = new EventWaitHandle(false, EventResetMode.AutoReset, quitName);
            winStarted.Set();
            quit.WaitOne();
            Thread.Sleep(300);
        });
        winApp.Start();
        winStarted.Wait();
        Eq(true, InstanceControl.RequestQuit(TimeSpan.FromSeconds(10), mutexName, quitName), "Windows: quit through the named event");
        winApp.Join();
        Eq(false, InstanceControl.IsRunning(mutexName), "Windows: gone after quit");
    }
}

// ---- Firefox and the Windows certificate store ----
{
    const string pref = "security.enterprise_roots.enabled";
    var off = $"user_pref(\"{pref}\", false);\n";
    var on = $"user_pref(\"{pref}\", true);\n";
    Eq((bool?)null, FirefoxTrust.ReadSetting("user_pref(\"other\", false);\n"), "Firefox: nothing said");
    Eq((bool?)false, FirefoxTrust.ReadSetting(on + off), "Firefox: the last line wins");
    Eq((bool?)null, FirefoxTrust.ReadSetting("// " + off), "Firefox: a commented line does not count");

    var home = Path.Combine(Path.GetTempPath(), "ps-ff-" + Guid.NewGuid().ToString("N"));
    var roaming = Path.Combine(home, "Roaming");
    var local = Path.Combine(home, "Local");
    string Profile(string root, string name, string? prefs, string? user = null)
    {
        var dir = Path.Combine(root, "Mozilla", "Firefox", "Profiles", name);
        Directory.CreateDirectory(dir);
        if (prefs is not null) File.WriteAllText(Path.Combine(dir, "prefs.js"), prefs);
        if (user is not null) File.WriteAllText(Path.Combine(dir, "user.js"), user);
        return dir;
    }

    Eq(0, FirefoxTrust.Profiles(roaming, local).Count, "Firefox: not installed");
    var normal = Profile(roaming, "a.default", "");
    var disabled = Profile(roaming, "b.work", off);
    var mine = Profile(roaming, "c.userjs", "", "user_pref(\"mine\", 1);\r\n" + off.Replace("\n", "\r\n"));
    var overridden = Profile(roaming, "d.override", off, on);
    Profile(roaming, "e.unused", null);
    var store = Profile(Path.Combine(local, "Packages", "Mozilla.Firefox_abc", "LocalCache", "Roaming"), "f.store", off);

    var all = FirefoxTrust.Profiles(roaming, local);
    Eq(5, all.Count, "Firefox: profiles that have a prefs.js, the Store one included");
    var turnedOff = FirefoxTrust.TurnedOff(all);
    Eq("b.work,c.userjs,f.store", string.Join(",", turnedOff.Select(Path.GetFileName).Order()), "Firefox: turned off");

    var before = File.ReadAllText(Path.Combine(mine, "user.js"));
    Eq(3, FirefoxTrust.TurnOn(turnedOff), "Firefox: turned on in three");
    Eq(0, FirefoxTrust.TurnedOff(all).Count, "Firefox: none left");
    Eq(true, File.ReadAllText(Path.Combine(mine, "user.js")).StartsWith(before), "Firefox: the user's lines are kept");
    Eq(0, FirefoxTrust.TurnOn(all.Where(p => p == disabled)), "Firefox: a second time changes nothing");
    Eq(false, File.Exists(Path.Combine(normal, "user.js")), "Firefox: a profile on default is not touched");

    Eq(3, FirefoxTrust.Undo(all), "Firefox: undone");
    Eq(before, File.ReadAllText(Path.Combine(mine, "user.js")), "Firefox: user.js as it was");
    Eq(false, File.Exists(Path.Combine(disabled, "user.js")), "Firefox: our own user.js is removed");
    Eq(on, File.ReadAllText(Path.Combine(overridden, "user.js")), "Firefox: a line we did not add stays");
    Eq(false, File.Exists(Path.Combine(store, "user.js")), "Firefox: the Store profile too");
    Directory.Delete(home, true);
}

// ---- DNS for the whole computer ----
{
    Eq("quad9", DnsProviders.Find("QUAD9")?.Id, "dns: found by id, any case");
    Eq((DnsProvider?)null, DnsProviders.Find("off"), "dns: off is no provider");
    Eq(true, DnsProviders.All.All(p => p.Addresses.All(a => System.Net.IPAddress.TryParse(a, out _)) && p.DohTemplate.StartsWith("https://")), "dns: addresses and templates are well formed");

    static IReadOnlyList<System.Net.IPAddress> Servers(params string[] a) => a.Select(System.Net.IPAddress.Parse).ToList();
    var q = DnsProviders.Quad9;
    Eq(true, SystemDns.InEffect(q, [Servers("9.9.9.9", "149.112.112.112", "2620:fe::fe")]), "dns: in effect");
    Eq(true, SystemDns.InEffect(q, [Servers("9.9.9.9", "fec0:0:0:ffff::1")]), "dns: Windows' IPv6 placeholders do not count against it");
    Eq(false, SystemDns.InEffect(q, [Servers("9.9.9.9"), Servers("10.8.0.1")]), "dns: a VPN adapter with its own server");
    Eq(false, SystemDns.InEffect(q, [Servers("9.9.9.9", "192.168.1.1")]), "dns: another server beside ours");
    Eq(false, SystemDns.InEffect(q, []), "dns: no network");

    foreach (var provider in DnsProviders.All.Append(null))
    {
        var script = DnsScripts.For(provider);
        var name = provider?.Id ?? "off";
        Eq(false, script.Contains('"'), $"dns {name}: no double quotes in the script");
        Eq(false, script.Contains("__"), $"dns {name}: every placeholder filled");
        Eq(true, script.Contains("Restore-Dns"), $"dns {name}: starts from the user's own settings");
    }

    Eq(true, DnsScripts.For(q).Contains("$servers = @('9.9.9.9', '149.112.112.112', '2620:fe::fe', '2620:fe::9')"), "dns: Quad9 servers in its script");
    Eq(false, DnsScripts.For(null).Contains("$servers"), "dns: off sets no server");
    Eq(false, SystemDns.Read().Provider is not null && !OperatingSystem.IsWindows(), "dns: nothing to read outside Windows");
}

fail += await UpdateTests.RunAsync();
fail += await AdultTests.RunAsync();
fail += AppRuleTests.Run();

Console.WriteLine(fail==0?"ALL OK":$"{fail} FAILED");
return fail;

static class Ext { public static T Also<T>(this T x, Action<T> a) { a(x); return x; } }
