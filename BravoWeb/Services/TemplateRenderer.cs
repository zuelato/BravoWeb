using System.Text.Json;
using System.Text.RegularExpressions;

namespace BravoWeb.Services;

// merges template html with fragment datajson -> replaces {{KEY}} placeholders
public class TemplateRenderer
{
    // templateHtml + dataJson -> resolved html
    public string Render(string templateHtml, string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(templateHtml))
            return templateHtml ?? string.Empty;

        if (string.IsNullOrWhiteSpace(dataJson))
            return StripUnknown(templateHtml);

        Dictionary<string, string>? data;
        try
        {
            data = JsonSerializer.Deserialize<Dictionary<string, string>>(dataJson);
        }
        catch (JsonException)
        {
            return StripUnknown(templateHtml);
        }

        var result = templateHtml;
        if (data is not null)
        {
            foreach (var kvp in data)
            {
                result = result.Replace("{{" + kvp.Key + "}}", kvp.Value ?? "", StringComparison.Ordinal);
            }
        }

        return StripUnknown(result);
    }

    // leftover {{KEYS}} stay out of the public page when a field was left blank
    private static string StripUnknown(string html) =>
        Regex.Replace(html, @"\{\{[A-Z0-9_]+\}\}", "");
}
