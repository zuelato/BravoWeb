using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ganss.Xss;

namespace BravoWeb.Services;

/// <summary>
/// Stops stored HTML from becoming script on the public site or in the admin preview.
/// Text is encoded when it is inserted into a template. Markup is reduced to a safe tag set.
/// </summary>
public static class HtmlGuard
{
    private static readonly Regex UrlKey = new(
        @"(_HREF|_URL|_SRC|^HREF$|^URL$|_IMAGE$|^IMAGE$|^BG_IMAGE$)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SafeUrl = new(
        @"^(https?:\/\/[A-Za-z0-9\-._~:/?#\[\]@!$&*+,;=%]+|\/(?!\/)[A-Za-z0-9\-._~:/?#\[\]@!$&*+,;=%]*|#[A-Za-z0-9\-._~:/?#\[\]@!$&*+,;=%]*|mailto:[A-Za-z0-9\-._~:/?#\[\]@!$&*+,;=%]+|tel:[0-9+\-().]+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly JsonSerializerOptions ScriptOptions = new()
    {
        Encoder = JavaScriptEncoder.Default
    };

    private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

    public static bool IsUrlKey(string key) => !string.IsNullOrEmpty(key) && UrlKey.IsMatch(key);

    public static string EncodeText(string? value) => WebUtility.HtmlEncode(value ?? "");

    /// <summary>Returns a URL that cannot break out of an attribute, or empty when the value is not allowed.</summary>
    public static string CleanUrl(string? value)
    {
        var url = (value ?? "").Trim();
        if (url.Length == 0)
            return "";

        if (url.Contains('\\') || url.Contains('"') || url.Contains('\'') || url.Contains('<') || url.Contains('>') || url.Contains('(') || url.Contains(')') || url.Any(char.IsWhiteSpace))
            return "";

        if (url.StartsWith("//", StringComparison.Ordinal))
            return "";

        if (url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase))
            return "";

        return SafeUrl.IsMatch(url) ? url : "";
    }

    public static string SanitizeHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return html ?? "";

        return Sanitizer.Sanitize(html);
    }

    public static string SanitizeCss(string? css)
    {
        if (string.IsNullOrWhiteSpace(css))
            return css ?? "";

        var cleaned = Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline);
        cleaned = Regex.Replace(cleaned, @"</", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"expression\s*\(", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"javascript\s*:", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"vbscript\s*:", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"@import", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"-moz-binding", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"behavior\s*:", "", RegexOptions.IgnoreCase);
        cleaned = cleaned.Replace("<", "", StringComparison.Ordinal);
        return cleaned;
    }

    public static Dictionary<string, string> ReadData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, string>();

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (data == null)
                return new Dictionary<string, string>();

            var clean = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in data)
            {
                if (string.IsNullOrEmpty(pair.Key))
                    continue;
                clean[pair.Key] = IsUrlKey(pair.Key) ? CleanUrl(pair.Value) : pair.Value ?? "";
            }
            return clean;
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>();
        }
    }

    public static string SanitizeDataJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return json ?? "";

        return JsonSerializer.Serialize(ReadData(json), JsonOptions);
    }

    public static string ForScript(object? value) => JsonSerializer.Serialize(value, ScriptOptions);

    private static HtmlSanitizer CreateSanitizer()
    {
        var sanitizer = new HtmlSanitizer();
        foreach (var tag in new[]
        {
            "section", "article", "header", "footer", "nav", "main",
            "figure", "figcaption", "picture", "h1", "h2", "h3", "h4", "h5", "h6"
        })
        {
            sanitizer.AllowedTags.Add(tag);
        }

        sanitizer.AllowedAttributes.Add("class");
        sanitizer.AllowedAttributes.Add("id");
        sanitizer.AllowedAttributes.Add("style");
        sanitizer.AllowedAttributes.Add("alt");
        sanitizer.AllowedAttributes.Add("src");
        sanitizer.AllowedAttributes.Add("href");
        sanitizer.AllowedSchemes.Add("mailto");
        sanitizer.AllowedSchemes.Add("tel");
        sanitizer.AllowedCssProperties.Add("background");
        sanitizer.AllowedCssProperties.Add("background-image");
        sanitizer.AllowDataAttributes = true;
        return sanitizer;
    }
}
