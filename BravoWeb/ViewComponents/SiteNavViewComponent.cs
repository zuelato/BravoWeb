using BravoWeb.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.ViewComponents;

public record SiteNavItem(string Title, string Slug);

/// <summary>
/// Published pages for the public navbar and footer.
/// </summary>
public class SiteNavViewComponent : ViewComponent
{
    public const int BarLimit = 5;
    public const string RestKey = "SiteNav.Rest";

    private const string CacheKey = "SiteNav.Pages";
    private readonly AppDbContext _db;

    public SiteNavViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync(int? take = null)
    {
        if (HttpContext.Items[CacheKey] is not List<SiteNavItem> pages)
        {
            pages = await _db.SitePages
                .AsNoTracking()
                .Where(p => p.IsPublished)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Title)
                .Select(p => new SiteNavItem(p.Title, p.Slug))
                .ToListAsync();
            HttpContext.Items[CacheKey] = pages;
        }

        if (take is not int limit)
            return View(pages);

        HttpContext.Items[RestKey] = pages.Skip(limit).ToList();
        return View(pages.Take(limit).ToList());
    }
}
