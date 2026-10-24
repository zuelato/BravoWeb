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
    private readonly AppDbContext _db;

    public SiteNavViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var pages = await _db.SitePages
            .AsNoTracking()
            .Where(p => p.IsPublished)
            .OrderBy(p => p.Title)
            .Select(p => new SiteNavItem(p.Title, p.Slug))
            .ToListAsync();

        return View(pages);
    }
}
