using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Controllers;

[Authorize(Roles = "Admin")]
[Route("[controller]")]
public class ContentLogController : Controller
{
    private readonly AppDbContext _db;

    public ContentLogController(AppDbContext db) => _db = db;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var rows = await _db.ContentRevisions
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(400)
            .ToListAsync();

        var pages = rows
            .GroupBy(r => r.PageId.HasValue ? "page:" + r.PageId : "home")
            .Select(pageGroup =>
            {
                var latest = pageGroup.OrderByDescending(r => r.CreatedAt).First();
                return new ContentLogPage
                {
                    Title = latest.PageTitle,
                    Count = pageGroup.Count(),
                    LatestAt = latest.CreatedAt,
                    Slugs = pageGroup
                        .GroupBy(r => string.IsNullOrWhiteSpace(r.Slug) ? "/" : r.Slug)
                        .Select(slugGroup =>
                        {
                            var slugLatest = slugGroup.OrderByDescending(r => r.CreatedAt).First();
                            return new ContentLogSlug
                            {
                                Slug = slugLatest.Slug,
                                Count = slugGroup.Count(),
                                Blocks = slugGroup
                                    .GroupBy(r => r.FragmentId.HasValue ? "fragment:" + r.FragmentId : "block:" + r.BlockName)
                                    .Select(blockGroup =>
                                    {
                                        var blockLatest = blockGroup.OrderByDescending(r => r.CreatedAt).First();
                                        return new ContentLogBlock
                                        {
                                            Name = blockLatest.BlockName,
                                            Revisions = blockGroup
                                                .OrderByDescending(r => r.CreatedAt)
                                                .Select(r => new ContentLogRevision
                                                {
                                                    Action = r.Action,
                                                    ActorName = string.IsNullOrWhiteSpace(r.ActorName) ? "Không rõ" : r.ActorName,
                                                    When = ContentRevisionWriter.FormatWhen(r.CreatedAt),
                                                    Changes = ContentRevisionWriter.ReadChanges(r.ChangesJson)
                                                })
                                                .ToList()
                                        };
                                    })
                                    .OrderBy(b => b.Name, StringComparer.Ordinal)
                                    .ToList()
                            };
                        })
                        .OrderBy(s => s.Slug, StringComparer.Ordinal)
                        .ToList()
                };
            })
            .OrderByDescending(p => p.LatestAt)
            .ToList();

        return View(pages);
    }
}

public class ContentLogPage
{
    public string Title { get; set; } = "";
    public int Count { get; set; }
    public DateTime LatestAt { get; set; }
    public List<ContentLogSlug> Slugs { get; set; } = new();
}

public class ContentLogSlug
{
    public string Slug { get; set; } = "/";
    public int Count { get; set; }
    public List<ContentLogBlock> Blocks { get; set; } = new();
}

public class ContentLogBlock
{
    public string Name { get; set; } = "";
    public List<ContentLogRevision> Revisions { get; set; } = new();
}

public class ContentLogRevision
{
    public string Action { get; set; } = "";
    public string ActorName { get; set; } = "";
    public string When { get; set; } = "";
    public List<FieldChange> Changes { get; set; } = new();
}
