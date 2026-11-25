using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;

namespace BravoWeb.Controllers
{
    [Authorize]
    public class ContentFragmentsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ContentRevisionWriter _revisions;

        public ContentFragmentsController(AppDbContext context, IWebHostEnvironment env, ContentRevisionWriter revisions)
        {
            _context = context;
            _env = env;
            _revisions = revisions;
        }

        private void Clean(ContentFragment fragment)
        {
            fragment.HtmlContent = HtmlGuard.SanitizeHtml(fragment.HtmlContent);
            fragment.CssContent = HtmlGuard.SanitizeCss(fragment.CssContent);
            fragment.DataJson = HtmlGuard.SanitizeDataJson(fragment.DataJson);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(5 * 1024 * 1024)]
        public async Task<IActionResult> UploadImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "Chưa chọn ảnh." });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
            if (!allowed.Contains(ext))
                return BadRequest(new { error = "Chỉ nhận JPG, PNG, WEBP, GIF." });

            var folder = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            var name = Guid.NewGuid().ToString("N") + ext;
            await using (var stream = System.IO.File.Create(Path.Combine(folder, name)))
            {
                await file.CopyToAsync(stream);
            }

            return Ok(new { url = "/uploads/" + name });
        }

        // normalize display order -> 0, 1, 2, ... for a page scope
        private async Task NormalizeOrderAsync(int? pageId)
        {
            var ordered = await _context.ContentFragments
                .Where(f => f.PageId == pageId)
                .OrderBy(f => f.DisplayOrder)
                .ThenBy(f => f.Id)
                .ToListAsync();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].DisplayOrder != i)
                    ordered[i].DisplayOrder = i;
            }
            await _context.SaveChangesAsync();
        }

        public async Task<IActionResult> All()
        {
            var pages = await _context.SitePages
                .AsNoTracking()
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Title)
                .ToListAsync();

            var scopes = new List<int?> { null };
            scopes.AddRange(pages.Select(p => (int?)p.Id));
            foreach (var scope in scopes)
                await NormalizeOrderAsync(scope);

            var fragments = await _context.ContentFragments
                .AsNoTracking()
                .Include(f => f.Template)
                .OrderBy(f => f.DisplayOrder)
                .ThenBy(f => f.Id)
                .ToListAsync();

            var groups = new List<BlockBoardGroup>
            {
                new()
                {
                    PageId = null,
                    Title = "Trang chủ",
                    Path = "/",
                    Fragments = fragments.Where(f => f.PageId == null).ToList()
                }
            };
            groups.AddRange(pages.Select(page => new BlockBoardGroup
            {
                PageId = page.Id,
                Title = page.Title,
                Path = "/" + page.Slug,
                Fragments = fragments.Where(f => f.PageId == page.Id).ToList()
            }));

            return View(groups);
        }

        public async Task<IActionResult> Index(int? pageId)
        {
            await NormalizeOrderAsync(pageId);

            ViewBag.PageId = pageId;
            ViewBag.PageName = "Trang chủ";

            if (pageId.HasValue)
            {
                var page = await _context.SitePages.FindAsync(pageId.Value);
                if (page != null) ViewBag.PageName = page.Title;
            }

            var fragments = await _context.ContentFragments
                .Include(f => f.Template)
                .Where(f => f.PageId == pageId)
                .OrderBy(f => f.DisplayOrder)
                .ToListAsync();

            return View(fragments);
        }

        // ajax reorder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reorder([FromBody] List<int> orderedIds)
        {
            if (orderedIds == null || orderedIds.Count == 0)
                return BadRequest();

            var fragments = await _context.ContentFragments
                .Where(f => orderedIds.Contains(f.Id))
                .ToListAsync();
            var lookup = fragments.ToDictionary(f => f.Id);
            var beforeOrder = string.Join("\n", fragments
                .OrderBy(f => f.DisplayOrder)
                .ThenBy(f => f.Id)
                .Select(f => f.Name));

            for (int i = 0; i < orderedIds.Count; i++)
            {
                if (lookup.TryGetValue(orderedIds[i], out var fragment))
                    fragment.DisplayOrder = i;
            }

            var afterOrder = string.Join("\n", orderedIds
                .Where(lookup.ContainsKey)
                .Select(id => lookup[id].Name));
            if (beforeOrder != afterOrder && fragments.Count > 0)
            {
                var pageId = fragments.Select(f => f.PageId).Distinct().Count() == 1
                    ? fragments[0].PageId
                    : null;
                var page = pageId == null
                    ? null
                    : await _context.SitePages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == pageId);
                var place = ContentRevisionWriter.Place(page);
                var changes = new List<FieldChange>();
                ContentRevisionWriter.AddChange(changes, "Thứ tự", beforeOrder, afterOrder);
                _revisions.Add(User, "Đổi thứ tự", place.Title, place.Slug, pageId, null, "Thứ tự block", changes);
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var fragment = await _context.ContentFragments.FirstOrDefaultAsync(m => m.Id == id);
            if (fragment == null) return NotFound();
            ViewBag.PageId = fragment.PageId;
            return View(fragment);
        }

        public IActionResult Create(int? pageId)
        {
            var fragment = new ContentFragment { PageId = pageId };
            ViewBag.PageId = pageId;
            return View(fragment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Name,HtmlContent,CssContent,JsContent,PageId,TemplateId,DataJson")] ContentFragment contentFragment)
        {
            if (ModelState.IsValid)
            {
                Clean(contentFragment);
                // push existing fragments down -> new one goes to top
                var allFragments = await _context.ContentFragments
                    .Where(f => f.PageId == contentFragment.PageId)
                    .ToListAsync();
                foreach (var f in allFragments)
                    f.DisplayOrder += 1;

                contentFragment.DisplayOrder = 0;
                contentFragment.CreatedAt = DateTime.UtcNow;
                contentFragment.CreatedById = User.GetUserId();

                _context.Add(contentFragment);
                await _context.SaveChangesAsync();
                await LogFragmentAsync("Tạo", contentFragment, null);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { pageId = contentFragment.PageId });
            }
            ViewBag.PageId = contentFragment.PageId;
            return View(contentFragment);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var fragment = await _context.ContentFragments
                .Include(f => f.Template)
                .FirstOrDefaultAsync(f => f.Id == id);
            if (fragment == null) return NotFound();
            ViewBag.PageId = fragment.PageId;
            return View(fragment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,HtmlContent,CssContent,JsContent,TemplateId,DataJson")] ContentFragment contentFragment)
        {
            if (id != contentFragment.Id) return NotFound();
            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.ContentFragments.FirstOrDefaultAsync(f => f.Id == id);
                    if (existing == null) return NotFound();
                    var before = Snapshot(existing);
                    Clean(contentFragment);
                    existing.Name = contentFragment.Name;
                    existing.HtmlContent = contentFragment.HtmlContent;
                    existing.CssContent = contentFragment.CssContent;
                    existing.JsContent = contentFragment.JsContent;
                    existing.TemplateId = contentFragment.TemplateId;
                    existing.DataJson = contentFragment.DataJson;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.UpdatedById = User.GetUserId();
                    // keep existing display order + page id
                    await LogFragmentAsync("Sửa", existing, before);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ContentFragmentExists(contentFragment.Id)) return NotFound();
                    throw;
                }
                var frag = await _context.ContentFragments.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
                return RedirectToAction(nameof(Index), new { pageId = frag?.PageId });
            }
            return View(contentFragment);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var fragment = await _context.ContentFragments.FirstOrDefaultAsync(m => m.Id == id);
            if (fragment == null) return NotFound();
            ViewBag.PageId = fragment.PageId;
            return View(fragment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var fragment = await _context.ContentFragments.FindAsync(id);
            int? pageId = fragment?.PageId;
            if (fragment != null)
            {
                await LogFragmentAsync("Xóa", fragment, Snapshot(fragment));
                _context.ContentFragments.Remove(fragment);
                await _context.SaveChangesAsync();
                await NormalizeOrderAsync(pageId);
            }
            return RedirectToAction(nameof(Index), new { pageId });
        }

        private bool ContentFragmentExists(int id)
        {
            return _context.ContentFragments.Any(e => e.Id == id);
        }

        private sealed record FragmentSnapshot(string Name, string Html, string? Css, string? Js, int? TemplateId, string? DataJson);

        private static FragmentSnapshot Snapshot(ContentFragment fragment) => new(
            fragment.Name,
            fragment.HtmlContent,
            fragment.CssContent,
            fragment.JsContent,
            fragment.TemplateId,
            fragment.DataJson);

        private static string VisibleHtml(string? html) =>
            html == "<!-- rendered from template -->" ? "" : html ?? "";

        private async Task<string> TemplateNameAsync(int? id)
        {
            if (id == null)
                return "";
            return await _context.CustomTemplates.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => t.Name)
                .FirstOrDefaultAsync() ?? "";
        }

        private async Task LogFragmentAsync(string action, ContentFragment current, FragmentSnapshot? before)
        {
            var page = current.PageId == null
                ? null
                : await _context.SitePages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == current.PageId);
            var place = ContentRevisionWriter.Place(page);
            var beforeTemplate = before == null ? "" : await TemplateNameAsync(before.TemplateId);
            var afterTemplate = action == "Xóa" ? "" : await TemplateNameAsync(current.TemplateId);

            var changes = new List<FieldChange>();
            if (before == null)
            {
                ContentRevisionWriter.AddChange(changes, "Tên", "", current.Name);
                ContentRevisionWriter.AddChange(changes, "Mẫu", "", afterTemplate);
                ContentRevisionWriter.AddChange(changes, "HTML", "", VisibleHtml(current.HtmlContent));
                ContentRevisionWriter.AddChange(changes, "CSS", "", current.CssContent);
                ContentRevisionWriter.AddDataChanges(changes, null, current.DataJson);
            }
            else if (action == "Xóa")
            {
                ContentRevisionWriter.AddChange(changes, "Tên", before.Name, "");
                ContentRevisionWriter.AddChange(changes, "Mẫu", beforeTemplate, "");
                ContentRevisionWriter.AddChange(changes, "HTML", VisibleHtml(before.Html), "");
                ContentRevisionWriter.AddChange(changes, "CSS", before.Css, "");
                ContentRevisionWriter.AddDataChanges(changes, before.DataJson, null);
            }
            else
            {
                ContentRevisionWriter.AddChange(changes, "Tên", before.Name, current.Name);
                ContentRevisionWriter.AddChange(changes, "Mẫu", beforeTemplate, afterTemplate);
                ContentRevisionWriter.AddChange(changes, "HTML", VisibleHtml(before.Html), VisibleHtml(current.HtmlContent));
                ContentRevisionWriter.AddChange(changes, "CSS", before.Css, current.CssContent);
                ContentRevisionWriter.AddChange(changes, "JS", before.Js, current.JsContent);
                ContentRevisionWriter.AddDataChanges(changes, before.DataJson, current.DataJson);
            }

            _revisions.Add(User, action, place.Title, place.Slug, current.PageId, current.Id == 0 ? null : current.Id, current.Name, changes);
        }
    }
}
