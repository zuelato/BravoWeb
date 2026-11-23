using BravoWeb.Services;

namespace BravoWeb.Tests;

public class TemplateRendererTests
{
    private readonly TemplateRenderer _renderer = new();

    [Fact]
    public void Render_FillsKnownFieldsAndDropsBlankOnes()
    {
        var html = _renderer.Render(
            "<h2>{{TITLE}}</h2><p>{{UNUSED}}</p>",
            """{"TITLE":"Xin chào"}""");

        Assert.Contains("Xin chào", html);
        Assert.DoesNotContain("{{UNUSED}}", html);
    }

    [Fact]
    public void Render_EncodesTextAndDropsUnsafeLinks()
    {
        var hero = RepoFile("BravoWeb/wwwroot/templates/hero.html");
        var html = _renderer.Render(hero, """
            {"KICKER":"A","TITLE":"<img src=x onerror=alert(1)>","SUBTITLE":"ok","CTA_TEXT":"Go","CTA_HREF":"javascript:alert(1)","BG_IMAGE":"/uploads/a.jpg"}
            """);

        Assert.Contains("bw-hero", html);
        Assert.Contains("/uploads/a.jpg", html);
        Assert.Contains("&lt;img", html);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Render_SanitizesTemplateMarkupEvenWhenDataIsMissing()
    {
        var html = _renderer.Render("<section class=\"bw\"><script>alert(1)</script><p>{{TITLE}}</p></section>", null);

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("{{TITLE}}", html);
        Assert.Contains("class=\"bw\"", html);
    }

    [Fact]
    public void Render_SanitizesWhenDataJsonIsNotAnObject()
    {
        var html = _renderer.Render("<p onclick=\"alert(1)\">{{TITLE}}</p>", "[1,2]");

        Assert.DoesNotContain("onclick", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("{{TITLE}}", html);
    }

    private static string RepoFile(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "BravoWeb.sln")))
            dir = dir.Parent;

        if (dir == null)
            throw new InvalidOperationException("Could not find the repository root from the test output.");

        return File.ReadAllText(Path.Combine(dir.FullName, relative));
    }
}
