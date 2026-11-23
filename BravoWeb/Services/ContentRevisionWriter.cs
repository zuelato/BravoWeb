using System.Security.Claims;
using System.Text.Json;
using BravoWeb.Data;
using BravoWeb.Models;

namespace BravoWeb.Services;

public class ContentRevisionWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly AppDbContext _db;

    public ContentRevisionWriter(AppDbContext db) => _db = db;

    public static (string Title, string Slug) Place(SitePage? page) =>
        page == null
            ? ("Trang chủ", "/")
            : (page.Title, "/" + page.Slug.Trim().TrimStart('/'));

    public void Add(
        ClaimsPrincipal user,
        string action,
        string pageTitle,
        string slug,
        int? pageId,
        int? fragmentId,
        string blockName,
        IReadOnlyList<FieldChange> changes)
    {
        if (changes.Count == 0)
            return;

        _db.ContentRevisions.Add(new ContentRevision
        {
            CreatedAt = DateTime.UtcNow,
            UserId = user.GetUserId(),
            ActorName = user.Identity?.Name ?? "",
            Action = action,
            PageTitle = Cut(pageTitle, 200),
            Slug = Cut(string.IsNullOrWhiteSpace(slug) ? "/" : slug, 120),
            PageId = pageId,
            FragmentId = fragmentId,
            BlockName = Cut(string.IsNullOrWhiteSpace(blockName) ? "Block" : blockName, 120),
            ChangesJson = JsonSerializer.Serialize(changes, JsonOptions)
        });
    }

    public static void AddChange(List<FieldChange> changes, string field, string? before, string? after)
    {
        var left = before ?? "";
        var right = after ?? "";
        if (left == right)
            return;

        changes.Add(new FieldChange
        {
            Field = field,
            Before = Cut(left, 4000),
            After = Cut(right, 4000)
        });
    }

    public static void AddDataChanges(List<FieldChange> changes, string? beforeJson, string? afterJson)
    {
        var before = Parse(beforeJson);
        var after = Parse(afterJson);
        foreach (var key in before.Keys.Union(after.Keys).OrderBy(key => key, StringComparer.Ordinal))
        {
            before.TryGetValue(key, out var left);
            after.TryGetValue(key, out var right);
            AddChange(changes, key, left, right);
        }
    }

    public static List<FieldChange> ReadChanges(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<FieldChange>();

        try
        {
            return JsonSerializer.Deserialize<List<FieldChange>>(json, JsonOptions) ?? new List<FieldChange>();
        }
        catch (JsonException)
        {
            return new List<FieldChange>();
        }
    }

    public static string FormatWhen(DateTime utc)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
        return local.ToString("dd/MM/yyyy HH:mm") + " ICT";
    }

    private static Dictionary<string, string> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, string>();

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string> { ["Dữ liệu"] = json };
        }
    }

    private static string Cut(string value, int max)
    {
        if (value.Length <= max)
            return value;
        return value[..max] + "…";
    }
}
