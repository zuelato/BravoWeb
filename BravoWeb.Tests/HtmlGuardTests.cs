using BravoWeb.Services;

namespace BravoWeb.Tests;

public class HtmlGuardTests
{
    [Fact]
    public void EncodeText_TurnsMarkupIntoText()
    {
        var encoded = HtmlGuard.EncodeText("<b>a & b</b>");

        Assert.Equal("&lt;b&gt;a &amp; b&lt;/b&gt;", encoded);
        Assert.Equal("", HtmlGuard.EncodeText(null));
    }

    [Theory]
    [InlineData("https://atria.example/a.jpg")]
    [InlineData("http://localhost/uploads/a.jpg")]
    [InlineData("/uploads/a.jpg")]
    [InlineData("#lien-he")]
    [InlineData("mailto:hello@atria.local")]
    [InlineData("tel:+84900000000")]
    public void CleanUrl_KeepsSafeDestinations(string url)
    {
        Assert.Equal(url, HtmlGuard.CleanUrl(url));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt:alert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("//evil.example/a.js")]
    [InlineData("/uploads/a.jpg\" onload=\"alert(1)")]
    [InlineData("/uploads/a.jpg' onclick='alert(1)")]
    [InlineData("https://ok.example/a b.jpg")]
    [InlineData("..\\windows\\system32")]
    public void CleanUrl_RejectsScriptableOrBreakoutValues(string url)
    {
        Assert.Equal("", HtmlGuard.CleanUrl(url));
    }

    [Theory]
    [InlineData("CTA_HREF", true)]
    [InlineData("BG_IMAGE", true)]
    [InlineData("CARD_1_IMAGE", true)]
    [InlineData("TITLE", false)]
    [InlineData("SUBTITLE", false)]
    public void IsUrlKey_MatchesLinkAndImageFields(string key, bool expected)
    {
        Assert.Equal(expected, HtmlGuard.IsUrlKey(key));
    }

    [Fact]
    public void SanitizeHtml_RemovesScriptHandlersAndKeepsLayout()
    {
        var html = HtmlGuard.SanitizeHtml(
            "<section class=\"bw\"><script>alert(1)</script><a href=\"javascript:alert(1)\">x</a><p onclick=\"alert(1)\">hi</p></section>");

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("class=\"bw\"", html);
        Assert.Contains(">hi<", html);
    }

    [Fact]
    public void SanitizeCss_CannotCloseTheStyleTag()
    {
        var css = HtmlGuard.SanitizeCss("body{color:red}</style><script>alert(1)</script>expression(alert(1))");

        Assert.DoesNotContain("<", css);
        Assert.DoesNotContain("expression(", css, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SanitizeDataJson_CleansUrlFieldsAndKeepsText()
    {
        var json = HtmlGuard.SanitizeDataJson("""{"TITLE":"<b>Atria</b>","CTA_HREF":"javascript:alert(1)","BG_IMAGE":"/uploads/a.jpg"}""");
        var data = HtmlGuard.ReadData(json);

        Assert.Equal("<b>Atria</b>", data["TITLE"]);
        Assert.Equal("", data["CTA_HREF"]);
        Assert.Equal("/uploads/a.jpg", data["BG_IMAGE"]);
    }

    [Fact]
    public void ReadData_ReturnsEmptyForBrokenJson()
    {
        Assert.Empty(HtmlGuard.ReadData("{"));
        Assert.Empty(HtmlGuard.ReadData(null));
    }

    [Fact]
    public void ForScript_EscapesAClosingScriptTag()
    {
        var script = HtmlGuard.ForScript("</script><script>alert(1)</script>");

        Assert.DoesNotContain("</script>", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\\u003C", script);
    }
}
