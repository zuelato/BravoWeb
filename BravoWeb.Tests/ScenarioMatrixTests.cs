using System.Security.Claims;
using System.Text.Json;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.Extensions.Configuration;

namespace BravoWeb.Tests;

public class ScenarioMatrixTests
{
    private readonly TemplateRenderer _renderer = new();

    public static IEnumerable<object[]> SafeUrls()
    {
        yield return Row("https://atria.example/a.jpg", "https://atria.example/a.jpg");
        yield return Row("http://localhost/uploads/a.jpg", "http://localhost/uploads/a.jpg");
        yield return Row("/uploads/a.jpg", "/uploads/a.jpg");
        yield return Row("#lien-he", "#lien-he");
        yield return Row("mailto:hello@atria.local", "mailto:hello@atria.local");
        yield return Row("tel:+84900000000", "tel:+84900000000");
        yield return Row("  https://atria.example/a.jpg  ", "https://atria.example/a.jpg");
        yield return Row("HTTPS://EXAMPLE.COM/A", "HTTPS://EXAMPLE.COM/A");
        yield return Row("/uploads/a.jpg?x=1&y=2#top", "/uploads/a.jpg?x=1&y=2#top");
        yield return Row("http://127.0.0.1:8088/a", "http://127.0.0.1:8088/a");
        yield return Row("mailto:Hello+tag@Atria.Local", "mailto:Hello+tag@Atria.Local");
        yield return Row("#", "#");
        yield return Row("/", "/");
        yield return Row("tel:+84-90.000", "tel:+84-90.000");
    }

    public static IEnumerable<object[]> UnsafeUrls()
    {
        yield return Row("javascript:alert(1)");
        yield return Row("JaVaScRiPt:alert(1)");
        yield return Row("data:text/html,<script>alert(1)</script>");
        yield return Row("vbscript:msgbox(1)");
        yield return Row("//evil.example/a.js");
        yield return Row("/uploads/a.jpg\" onload=\"alert(1)");
        yield return Row("/uploads/a.jpg' onclick='alert(1)");
        yield return Row("https://ok.example/a b.jpg");
        yield return Row("..\\windows\\system32");
        yield return Row("ftp://example.com/a");
        yield return Row("javascript:alert1");
        yield return Row("https://");
        yield return Row("uploads/a.jpg");
        yield return Row("tel:abc");
        yield return Row("mailto:");
        yield return Row("https://ok.example/a(1).jpg");
    }

    public static IEnumerable<object[]> UrlKeys()
    {
        yield return Row("CTA_HREF", true);
        yield return Row("bg_image", true);
        yield return Row("CARD_1_IMAGE", true);
        yield return Row("href", true);
        yield return Row("IMAGE", true);
        yield return Row("HERO_URL", true);
        yield return Row("A_SRC", true);
        yield return Row("LINK_HREF", true);
        yield return Row("TITLE", false);
        yield return Row("SRC", false);
        yield return Row("BGIMAGE", false);
        yield return Row("HREF_TEXT", false);
    }

    public static IEnumerable<object[]> EncodedText()
    {
        yield return Row("<b>a & b</b>", "&lt;b&gt;a &amp; b&lt;/b&gt;");
        yield return Row(null, "");
        yield return Row("", "");
        yield return Row("\"", "&quot;");
        yield return Row("'", "&#39;");
        yield return Row("Àtria", "&#192;tria");
        yield return Row("a<b", "a&lt;b");
        yield return Row("&amp;", "&amp;amp;");
    }

    public static IEnumerable<object[]> HtmlPayloads()
    {
        yield return Row("<p>keep-me</p><script>alert(1)</script>");
        yield return Row("<p onclick=\"alert(1)\">keep-me</p>");
        yield return Row("<img src=x onerror=alert(1)><p>keep-me</p>");
        yield return Row("<a href=\"javascript:alert(1)\">keep-me</a>");
        yield return Row("<a href=\"JaVaScRiPt:alert(1)\">keep-me</a>");
        yield return Row("<svg onload=alert(1)><p>keep-me</p></svg>");
        yield return Row("<math><script>alert(1)</script></math><p>keep-me</p>");
        yield return Row("<p style=\"width:expression(alert(1))\">keep-me</p>");
        yield return Row("<a href=\"vbscript:msgbox(1)\">keep-me</a>");
        yield return Row("<section class=\"bw\"><h2 id=\"top\">keep-me</h2></section>");
    }

    public static IEnumerable<object[]> CssPayloads()
    {
        yield return Row("</style><script>alert(1)</script>");
        yield return Row("expression(alert(1))");
        yield return Row("javascript:alert(1)");
        yield return Row("@import url(evil.css)");
        yield return Row("behavior:url(x)");
        yield return Row("-moz-binding:url(x)");
        yield return Row("/* <script>alert(1)</script> */");
        yield return Row("vbscript:msg");
    }

    public static IEnumerable<object[]> TextAttacks()
    {
        yield return Row("<b>Atria</b>");
        yield return Row("<img src=x onerror=alert(1)>");
        yield return Row("<script>alert(1)</script>");
        yield return Row("\"><script>alert(1)</script>");
        yield return Row("Xin chào & bạn");
        yield return Row("{{title}}");
        yield return Row("a'b");
        yield return Row("line\nbreak");
        yield return Row("javascript:alert(1)");
        yield return Row("<ScRiPt>alert(1)</ScRiPt>");
    }

    public static IEnumerable<object[]> UrlFields()
    {
        yield return Row("CTA_HREF", "https://atria.example/a.jpg");
        yield return Row("BG_IMAGE", "/uploads/a.jpg");
        yield return Row("HREF", "#lien-he");
        yield return Row("IMAGE", "http://localhost/uploads/a.jpg");
        yield return Row("LINK_URL", "mailto:hello@atria.local");
        yield return Row("CTA_HREF", "javascript:alert(1)");
        yield return Row("BG_IMAGE", "data:text/html,hi");
        yield return Row("HREF", "//evil.example/a.js");
        yield return Row("CARD_1_IMAGE", "/uploads/a.jpg\" onload=\"alert(1)");
        yield return Row("A_SRC", "vbscript:msgbox(1)");
    }

    public static IEnumerable<object[]> MissingData()
    {
        yield return new object[] { null! };
        yield return Row("");
        yield return Row("   ");
        yield return Row("{");
        yield return Row("[]");
        yield return Row("null");
    }

    public static IEnumerable<object[]> Pages()
    {
        yield return Row(true, "", "", "Trang chủ", "/");
        yield return Row(false, "Giới thiệu", "gioi-thieu", "Giới thiệu", "/gioi-thieu");
        yield return Row(false, "Liên hệ", "/lien-he", "Liên hệ", "/lien-he");
        yield return Row(false, "Tin", "  tin-tuc  ", "Tin", "/tin-tuc");
        yield return Row(false, "Trống", "", "Trống", "/");
        yield return Row(false, "Mục", "///muc", "Mục", "/muc");
    }

    public static IEnumerable<object[]> Edits()
    {
        yield return Row("same", "same", false);
        yield return Row(null, null, false);
        yield return Row(null, "", false);
        yield return Row("A", "B", true);
        yield return Row("", "len:4000", true);
        yield return Row(null, "len:4001", true);
    }

    public static IEnumerable<object[]> DataEdits()
    {
        yield return Row("""{"TITLE":"Cũ","CTA_HREF":"#"}""", """{"TITLE":"Mới","CTA_HREF":"#"}""", 1, "TITLE");
        yield return Row("""{"A":"1","B":"2"}""", """{"B":"2","C":"3"}""", 2, "A");
        yield return Row("""{"TITLE":"A"}""", """{"TITLE":"A"}""", 0, "");
        yield return Row("""{"TITLE":"A"}""", "{", 2, "Dữ liệu");
    }

    public static IEnumerable<object[]> VietnamTimes()
    {
        yield return Row(2026, 11, 23, 4, 0, "23/11/2026 11:00 ICT");
        yield return Row(2026, 1, 1, 0, 0, "01/01/2026 07:00 ICT");
        yield return Row(2026, 1, 1, 17, 30, "02/01/2026 00:30 ICT");
        yield return Row(2026, 12, 31, 17, 0, "01/01/2027 00:00 ICT");
        yield return Row(2024, 2, 29, 16, 59, "29/02/2024 23:59 ICT");
        yield return Row(2026, 6, 15, 12, 0, "15/06/2026 19:00 ICT");
    }

    public static IEnumerable<object[]> Connections()
    {
        yield return Row("DefaultConnection", "Host=db;Database=bravoweb_db", true, "keep");
        yield return Row("DefaultConnection", "Host=db;Database=other", false, "keep");
        yield return Row("DefaultConnection", null, true, "fallback");
        yield return Row("DefaultConnection", "   ", true, "fallback");
        yield return Row("DefaultConnection", "   ", false, "throw");
        yield return Row("Logs", null, false, "throw");
    }

    public static IEnumerable<object[]> Providers()
    {
        yield return Row("SqLiTe", true);
        yield return Row("SQLITE", true);
        yield return Row("MySQL", false);
        yield return Row(" Sqlite ", false);
    }

    public static IEnumerable<object[]> CssRules()
    {
        yield return Row("body { color: red; }", "#fragment-9", "#fragment-9 { color: red; }", "body");
        yield return Row("HTML{color:red}", "#fragment-9", "#fragment-9 {color:red}", "html");
        yield return Row(":root { --a: 1; }", "#fragment-9", "#fragment-9 { --a: 1; }", ":root");
        yield return Row("h2, .bw-lead { margin: 0; }", "#fragment-9", "#fragment-9 .bw-lead", "body");
        yield return Row("@media (max-width: 700px) { .rev-diff { display: block; } }", "#fragment-9", "#fragment-9 .rev-diff", "");
        yield return Row("@keyframes spin { from { opacity: 0; } to { opacity: 1; } }", "#fragment-9", "@keyframes spin", "#fragment-9 from");
    }

    public static IEnumerable<object[]> Passwords()
    {
        yield return Row("Admin@12345");
        yield return Row("correct horse");
        yield return Row("mật khẩu dài 123");
        yield return Row("aaaaaaaa");
        yield return Row("P@ssw0rd!");
        yield return Row("quotes 'and' spaces");
    }

    public static IEnumerable<object[]> NewPasswords()
    {
        yield return Row("", false);
        yield return Row("short", false);
        yield return Row("1234567", false);
        yield return Row("12345678", true);
    }

    public static IEnumerable<object[]> UserIds()
    {
        yield return Row("12", 12);
        yield return Row("0", 0);
        yield return Row("-3", -3);
        yield return Row("08", 8);
    }

    public static IEnumerable<object[]> ScriptValues()
    {
        yield return Row("</script><script>alert(1)</script>", "\"\\u003C/script\\u003E\\u003Cscript\\u003Ealert(1)\\u003C/script\\u003E\"");
        yield return Row("<img src=x onerror=alert(1)>", "\"\\u003Cimg src=x onerror=alert(1)\\u003E\"");
        yield return Row("say \"hi\"", "\"say \\u0022hi\\u0022\"");
        yield return Row("</ScRiPt>", "\"\\u003C/ScRiPt\\u003E\"");
    }

    [Theory]
    [MemberData(nameof(SafeUrls))]
    public void CleanUrl_KeepsEachSafeDestination(string input, string expected)
    {
        Assert.Equal(expected, HtmlGuard.CleanUrl(input));
    }

    [Theory]
    [MemberData(nameof(UnsafeUrls))]
    public void CleanUrl_DropsEachUnsafeDestination(string input)
    {
        Assert.Equal("", HtmlGuard.CleanUrl(input));
    }

    [Theory]
    [MemberData(nameof(UrlKeys))]
    public void IsUrlKey_ClassifiesEachField(string key, bool expected)
    {
        Assert.Equal(expected, HtmlGuard.IsUrlKey(key));
    }

    [Theory]
    [MemberData(nameof(EncodedText))]
    public void EncodeText_EncodesEachValue(string? input, string expected)
    {
        Assert.Equal(expected, HtmlGuard.EncodeText(input));
    }

    [Theory]
    [MemberData(nameof(HtmlPayloads))]
    public void SanitizeHtml_StripsEachAttack(string html)
    {
        var clean = HtmlGuard.SanitizeHtml(html);

        Assert.Contains("keep-me", clean);
        Assert.DoesNotContain("<script", clean, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", clean, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", clean, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", clean, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onload", clean, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(CssPayloads))]
    public void SanitizeCss_StripsEachBreakout(string attack)
    {
        var css = HtmlGuard.SanitizeCss(attack + "h1{color:red}");

        Assert.Contains("color:red", css);
        Assert.DoesNotContain("<", css);
        Assert.DoesNotContain("expression(", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("vbscript:", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@import", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("-moz-binding", css, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("behavior:", css, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReadData_DropsBrokenDocuments()
    {
        Assert.Empty(HtmlGuard.ReadData(null));
        Assert.Empty(HtmlGuard.ReadData("{"));
        Assert.Empty(HtmlGuard.ReadData("[]"));
        Assert.Empty(HtmlGuard.ReadData("null"));
    }

    [Fact]
    public void ReadData_KeepsTextAndCleansUrls()
    {
        var text = HtmlGuard.ReadData("""{"TITLE":"<b>A</b>"}""");
        var urls = HtmlGuard.ReadData("""{"CTA_HREF":"javascript:alert(1)","BG_IMAGE":"/uploads/a.jpg"}""");

        Assert.Equal("<b>A</b>", text["TITLE"]);
        Assert.Equal("", urls["CTA_HREF"]);
        Assert.Equal("/uploads/a.jpg", urls["BG_IMAGE"]);
    }

    [Theory]
    [MemberData(nameof(ScriptValues))]
    public void ForScript_EscapesEachValue(string input, string expected)
    {
        var script = HtmlGuard.ForScript(input);

        Assert.Equal(expected, script);
        Assert.DoesNotContain("</script>", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<", script);
    }

    [Theory]
    [MemberData(nameof(TextAttacks))]
    public void Render_EncodesEachTextValue(string value)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, string> { ["TITLE"] = value });
        var html = _renderer.Render("<p>{{TITLE}}</p>", json);

        Assert.Contains(value, System.Net.WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(UrlFields))]
    public void Render_CleansEachUrlField(string key, string value)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, string> { [key] = value });
        var html = _renderer.Render("<a href=\"{{" + key + "}}\">x</a>", json);
        var safe = HtmlGuard.CleanUrl(value);

        Assert.Contains(HtmlGuard.EncodeText(safe), html);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("vbscript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:", html, StringComparison.OrdinalIgnoreCase);
        if (safe.Length == 0)
            Assert.DoesNotContain(value.Trim(), html);
    }

    [Theory]
    [MemberData(nameof(MissingData))]
    public void Render_SanitizesEachMissingPayload(string? dataJson)
    {
        var html = _renderer.Render("<section class=\"bw\"><script>alert(1)</script><p>{{TITLE}}</p></section>", dataJson);

        Assert.Contains("class=\"bw\"", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("{{TITLE}}", html);
    }

    [Theory]
    [MemberData(nameof(Pages))]
    public void Place_NormalizesEachSlug(bool missing, string title, string slug, string expectedTitle, string expectedSlug)
    {
        var place = ContentRevisionWriter.Place(missing ? null : new SitePage { Title = title, Slug = slug });

        Assert.Equal(expectedTitle, place.Title);
        Assert.Equal(expectedSlug, place.Slug);
    }

    [Theory]
    [MemberData(nameof(Edits))]
    public void AddChange_RecordsEachRealEdit(string? before, string? after, bool stored)
    {
        before = Expand(before);
        after = Expand(after);
        var changes = new List<FieldChange>();

        ContentRevisionWriter.AddChange(changes, "HTML", before, after);

        if (!stored)
        {
            Assert.Empty(changes);
            return;
        }

        var change = Assert.Single(changes);
        Assert.Equal("HTML", change.Field);
        if ((after ?? "").Length > 4000)
        {
            Assert.Equal(4001, change.After.Length);
            Assert.EndsWith("…", change.After);
        }
        else
        {
            Assert.Equal(after ?? "", change.After);
        }
    }

    [Theory]
    [MemberData(nameof(DataEdits))]
    public void AddDataChanges_ListsEachDifferentKey(string before, string after, int count, string field)
    {
        var changes = new List<FieldChange>();

        ContentRevisionWriter.AddDataChanges(changes, before, after);

        Assert.Equal(count, changes.Count);
        if (field.Length > 0)
            Assert.Contains(changes, change => change.Field == field);
    }

    [Theory]
    [MemberData(nameof(VietnamTimes))]
    public void FormatWhen_PrintsEachInstantInIct(int year, int month, int day, int hour, int minute, string expected)
    {
        var utc = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);

        Assert.Equal(expected, ContentRevisionWriter.FormatWhen(utc));
    }

    [Theory]
    [MemberData(nameof(Connections))]
    public void Resolve_HandlesEachConnectionValue(string name, string? configured, bool isDevelopment, string mode)
    {
        var values = new Dictionary<string, string?>();
        if (configured != null)
            values["ConnectionStrings:" + name] = configured;
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        if (mode == "throw")
        {
            var error = Assert.Throws<InvalidOperationException>(() =>
                DatabaseConfiguration.Resolve(config, name, DatabaseConfiguration.PostgresFallback, isDevelopment, out _));
            Assert.Contains(name, error.Message);
            Assert.Contains("appsettings.Example.json", error.Message);
            return;
        }

        var value = DatabaseConfiguration.Resolve(
            config, name, DatabaseConfiguration.PostgresFallback, isDevelopment, out var usedFallback);

        if (mode == "keep")
        {
            Assert.False(usedFallback);
            Assert.Equal(configured, value);
            return;
        }

        Assert.True(usedFallback);
        Assert.Equal(DatabaseConfiguration.PostgresFallback, value);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void IsSqlite_ReadsEachProvider(string? provider, bool expected)
    {
        var values = new Dictionary<string, string?>();
        if (provider != null)
            values["DatabaseProvider"] = provider;

        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();

        Assert.Equal(expected, DatabaseConfiguration.IsSqlite(config));
    }

    [Theory]
    [MemberData(nameof(CssRules))]
    public void Scope_RewritesEachRule(string css, string scope, string present, string absent)
    {
        var scoped = CssScoper.Scope(css, scope);

        Assert.Contains(present, scoped);
        if (absent.Length > 0)
            Assert.DoesNotContain(absent, scoped, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(Passwords))]
    public void VerifyPassword_AcceptsEachPasswordAndRejectsADifferentOne(string password)
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var hash = auth.HashPassword(password);

        Assert.True(auth.VerifyPassword(password, hash));
        Assert.False(auth.VerifyPassword(password + "x", hash));
        Assert.False(auth.VerifyPassword(password, "not-base64"));
    }

    [Theory]
    [MemberData(nameof(NewPasswords))]
    public async Task CreateUser_AcceptsOnlyLongEnoughPasswords(string password, bool success)
    {
        using var db = new SqliteDb();
        var auth = new UserAuthenticationService(db.Context);
        var name = "user" + password.Length;

        var created = await auth.CreateUserAsync(name, name + "@bravoweb.test", password, "Editor");

        Assert.Equal(success, created.Success);
        if (!success)
            Assert.Contains("8", created.Message);
    }

    [Theory]
    [MemberData(nameof(UserIds))]
    public void GetUserId_ParsesEachIdentifier(string raw, int expected)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, raw)]));

        Assert.Equal(expected, principal.GetUserId());
    }

    private static object[] Row(params object?[] values) => values!;

    private static string? Expand(string? value)
    {
        if (value == null || !value.StartsWith("len:", StringComparison.Ordinal))
            return value;
        return new string('x', int.Parse(value["len:".Length..]));
    }
}
