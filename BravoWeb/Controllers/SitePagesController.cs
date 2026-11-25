using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;

namespace BravoWeb.Controllers
{
    [Authorize]
    public class SitePagesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ContentRevisionWriter _revisions;

        public SitePagesController(AppDbContext context, ContentRevisionWriter revisions)
        {
            _context = context;
            _revisions = revisions;
        }

        public async Task<IActionResult> Index()
        {
            await ArrangeOrdersAsync();
            var pages = await _context.SitePages
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Id)
                .ToListAsync();
            return View(pages);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reorder([FromBody] List<int> orderedIds)
        {
            if (orderedIds == null || orderedIds.Count == 0)
                return BadRequest();

            var pages = await _context.SitePages.ToListAsync();
            var lookup = pages.ToDictionary(p => p.Id);
            var before = PublishedTitles(pages);

            var position = 0;
            var seen = new HashSet<int>();
            foreach (var id in orderedIds.Distinct())
            {
                if (lookup.TryGetValue(id, out var page) && page.IsPublished)
                {
                    page.DisplayOrder = position++;
                    seen.Add(page.Id);
                }
            }

            foreach (var page in pages
                .Where(p => p.IsPublished && !seen.Contains(p.Id))
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Id))
            {
                page.DisplayOrder = position++;
            }

            await ArrangeOrdersAsync();

            var after = PublishedTitles(pages);
            if (before != after)
            {
                var changes = new List<FieldChange>();
                ContentRevisionWriter.AddChange(changes, "Thứ tự", before, after);
                _revisions.Add(User, "Đổi thứ tự", "Trang và slug", "", null, null, "Thứ tự slug", changes);
                await _context.SaveChangesAsync();
            }

            return Ok();
        }

        private static string PublishedTitles(IEnumerable<SitePage> pages) =>
            string.Join("\n", pages
                .Where(p => p.IsPublished)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Title)
                .ThenBy(p => p.Id)
                .Select(p => p.Title));

        /// <summary>
        /// Published pages occupy 0..n in nav order. Unpublished pages follow them and never sit between nav items.
        /// </summary>
        private async Task ArrangeOrdersAsync()
        {
            var pages = await _context.SitePages.ToListAsync();
            var published = pages
                .Where(p => p.IsPublished)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Title)
                .ThenBy(p => p.Id)
                .ToList();
            var hidden = pages
                .Where(p => !p.IsPublished)
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Title)
                .ThenBy(p => p.Id)
                .ToList();

            var position = 0;
            foreach (var page in published)
                page.DisplayOrder = position++;
            foreach (var page in hidden)
                page.DisplayOrder = position++;

            await _context.SaveChangesAsync();
        }

        public IActionResult Create() => View(new SitePage());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Slug,MetaTitle,MetaDescription,IsPublished")] SitePage page)
        {
            // Normalize slug
            page.Slug = page.Slug?.Trim().ToLowerInvariant().Replace(" ", "-") ?? "";

            if (string.IsNullOrWhiteSpace(page.Slug))
            {
                ModelState.AddModelError("Slug", "Slug is required.");
            }
            else if (page.Slug is "admin" or "auth")
            {
                ModelState.AddModelError("Slug", "Slug này dành cho cổng quản trị.");
            }
            else if (await _context.SitePages.AnyAsync(p => p.Slug == page.Slug))
            {
                ModelState.AddModelError("Slug", "A page with this slug already exists.");
            }

            if (ModelState.IsValid)
            {
                page.DisplayOrder = int.MaxValue;
                page.CreatedAt = DateTime.UtcNow;
                page.CreatedById = User.GetUserId();
                _context.SitePages.Add(page);
                await _context.SaveChangesAsync();
                LogPage("Tạo", page, null);
                await ArrangeOrdersAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(page);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var page = await _context.SitePages.FindAsync(id);
            if (page == null) return NotFound();
            return View(page);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Slug,MetaTitle,MetaDescription,IsPublished")] SitePage page)
        {
            if (id != page.Id) return NotFound();

            var existingForSlug = await _context.SitePages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == page.Id);
            if (existingForSlug == null) return NotFound();

            page.Slug = existingForSlug.IsAboutPage
                ? existingForSlug.Slug
                : page.Slug?.Trim().ToLowerInvariant().Replace(" ", "-") ?? "";

            if (string.IsNullOrWhiteSpace(page.Slug))
            {
                ModelState.AddModelError("Slug", "Slug is required.");
            }
            else if (page.Slug is "admin" or "auth")
            {
                ModelState.AddModelError("Slug", "Slug này dành cho cổng quản trị.");
            }
            else if (await _context.SitePages.AnyAsync(p => p.Slug == page.Slug && p.Id != page.Id))
            {
                ModelState.AddModelError("Slug", "A page with this slug already exists.");
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.SitePages.FirstOrDefaultAsync(p => p.Id == page.Id);
                if (existing == null) return NotFound();

                var before = new SitePage
                {
                    Title = existing.Title,
                    Slug = existing.Slug,
                    MetaTitle = existing.MetaTitle,
                    MetaDescription = existing.MetaDescription,
                    IsPublished = existing.IsPublished
                };
                if (existing.IsPublished != page.IsPublished)
                    existing.DisplayOrder = int.MaxValue;
                existing.Title = page.Title;
                existing.Slug = page.Slug;
                existing.MetaTitle = page.MetaTitle;
                existing.MetaDescription = page.MetaDescription;
                existing.IsPublished = page.IsPublished;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedById = User.GetUserId();
                LogPage("Sửa", existing, before);
                await ArrangeOrdersAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(page);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var page = await _context.SitePages.FirstOrDefaultAsync(p => p.Id == id);
            if (page == null) return NotFound();
            if (page.IsAboutPage)
            {
                TempData["Notice"] = "Không thể xóa trang Giới thiệu.";
                return RedirectToAction(nameof(Index));
            }
            return View(page);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var page = await _context.SitePages.FindAsync(id);
            if (page != null)
            {
                if (page.IsAboutPage)
                {
                    TempData["Notice"] = "Không thể xóa trang Giới thiệu.";
                    return RedirectToAction(nameof(Index));
                }

                LogPage("Xóa", page, page);
                _context.SitePages.Remove(page); // cascade deletes fragments
                await ArrangeOrdersAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private void LogPage(string action, SitePage current, SitePage? before)
        {
            var changes = new List<FieldChange>();
            if (before == null || action == "Tạo")
            {
                ContentRevisionWriter.AddChange(changes, "Tiêu đề", "", current.Title);
                ContentRevisionWriter.AddChange(changes, "Slug", "", current.Slug);
                ContentRevisionWriter.AddChange(changes, "Tiêu đề SEO", "", current.MetaTitle);
                ContentRevisionWriter.AddChange(changes, "Mô tả SEO", "", current.MetaDescription);
                ContentRevisionWriter.AddChange(changes, "Xuất bản", "", current.IsPublished ? "Có" : "Không");
            }
            else if (action == "Xóa")
            {
                ContentRevisionWriter.AddChange(changes, "Tiêu đề", current.Title, "");
                ContentRevisionWriter.AddChange(changes, "Slug", current.Slug, "");
                ContentRevisionWriter.AddChange(changes, "Tiêu đề SEO", current.MetaTitle, "");
                ContentRevisionWriter.AddChange(changes, "Mô tả SEO", current.MetaDescription, "");
                ContentRevisionWriter.AddChange(changes, "Xuất bản", current.IsPublished ? "Có" : "Không", "");
            }
            else
            {
                ContentRevisionWriter.AddChange(changes, "Tiêu đề", before.Title, current.Title);
                ContentRevisionWriter.AddChange(changes, "Slug", before.Slug, current.Slug);
                ContentRevisionWriter.AddChange(changes, "Tiêu đề SEO", before.MetaTitle, current.MetaTitle);
                ContentRevisionWriter.AddChange(changes, "Mô tả SEO", before.MetaDescription, current.MetaDescription);
                ContentRevisionWriter.AddChange(changes, "Xuất bản", before.IsPublished ? "Có" : "Không", current.IsPublished ? "Có" : "Không");
            }

            var place = ContentRevisionWriter.Place(action == "Xóa" ? before ?? current : current);
            _revisions.Add(User, action, place.Title, place.Slug, current.Id == 0 ? null : current.Id, null, "Thông tin trang", changes);
        }
    }
}
