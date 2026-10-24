using BravoWeb.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Controllers;

[Authorize]
[Route("[controller]")]
public class AdminDashboardController : Controller
{
    private readonly AppDbContext _db;

    public AdminDashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    [HttpGet("index")]
    public async Task<IActionResult> Index()
    {
        var recentPages = await _db.SitePages
            .AsNoTracking()
            .OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt)
            .Take(5)
            .ToListAsync();

        var model = new AdminDashboardViewModel
        {
            PageCount = await _db.SitePages.CountAsync(),
            PublishedPageCount = await _db.SitePages.CountAsync(p => p.IsPublished),
            FragmentCount = await _db.ContentFragments.CountAsync(),
            TemplateCount = await _db.CustomTemplates.CountAsync(),
            RecentPages = recentPages
        };

        return View(model);
    }
}

public class AdminDashboardViewModel
{
    public int PageCount { get; set; }
    public int PublishedPageCount { get; set; }
    public int FragmentCount { get; set; }
    public int TemplateCount { get; set; }
    public List<BravoWeb.Models.SitePage> RecentPages { get; set; } = new();
}
