using BravoWeb.Services;

namespace BravoWeb.Tests;

public class CssScoperTests
{
    [Fact]
    public void Scope_PrefixesSelectorsAndReplacesBody()
    {
        var css = CssScoper.Scope("body { color: red; } h2, .bw-lead { margin: 0; }", "#fragment-4");

        Assert.Contains("#fragment-4 { color: red; }", css);
        Assert.Contains("#fragment-4 h2", css);
        Assert.Contains("#fragment-4 .bw-lead", css);
        Assert.DoesNotContain("body", css, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Scope_RecursesIntoMediaQueries()
    {
        var css = CssScoper.Scope("@media (max-width: 700px) { .rev-diff { display: block; } }", "#fragment-4");

        Assert.Contains("@media (max-width: 700px)", css);
        Assert.Contains("#fragment-4 .rev-diff", css);
    }
}
