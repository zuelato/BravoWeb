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

        public ContentFragmentsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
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

            for (int i = 0; i < orderedIds.Count; i++)
            {
                if (lookup.TryGetValue(orderedIds[i], out var fragment))
                    fragment.DisplayOrder = i;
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
                    existing.Name = contentFragment.Name;
                    existing.HtmlContent = contentFragment.HtmlContent;
                    existing.CssContent = contentFragment.CssContent;
                    existing.JsContent = contentFragment.JsContent;
                    existing.TemplateId = contentFragment.TemplateId;
                    existing.DataJson = contentFragment.DataJson;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.UpdatedById = User.GetUserId();
                    // keep existing display order + page id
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
    }
}
