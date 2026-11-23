using System.Threading.Tasks;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Pages.Admin.Fragments
{
    public class EditModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ContentRevisionWriter _revisions;

        public EditModel(AppDbContext db, ContentRevisionWriter revisions)
        {
            _db = db;
            _revisions = revisions;
        }

        [BindProperty]
        public ContentFragment Fragment { get; set; } = new ContentFragment();

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                Fragment = new ContentFragment();
                return Page();
            }

            var existing = await _db.ContentFragments.FindAsync(id.Value);
            if (existing == null) return NotFound();
            Fragment = existing;

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            Fragment.HtmlContent = HtmlGuard.SanitizeHtml(Fragment.HtmlContent);

            if (Fragment.Id == 0)
            {
                Fragment.CreatedAt = DateTime.UtcNow;
                Fragment.CreatedById = User.GetUserId();
                _db.ContentFragments.Add(Fragment);
                await _db.SaveChangesAsync();
                await LogRawAsync("Tạo", Fragment, null);
            }
            else
            {
                var existing = await _db.ContentFragments.FindAsync(Fragment.Id);
                if (existing == null) return NotFound();

                var beforeName = existing.Name;
                var beforeHtml = existing.HtmlContent;
                var beforeOrder = existing.DisplayOrder;
                existing.Name = Fragment.Name;
                existing.HtmlContent = Fragment.HtmlContent;
                existing.DisplayOrder = Fragment.DisplayOrder;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedById = User.GetUserId();
                await LogRawAsync("Sửa", existing, (beforeName, beforeHtml, beforeOrder));
            }

            await _db.SaveChangesAsync();
            return RedirectToPage("./Index");
        }

        private async Task LogRawAsync(string action, ContentFragment current, (string Name, string Html, int Order)? before)
        {
            var changes = new List<FieldChange>();
            if (before == null)
            {
                ContentRevisionWriter.AddChange(changes, "Tên", "", current.Name);
                ContentRevisionWriter.AddChange(changes, "Thứ tự", "", current.DisplayOrder.ToString());
                ContentRevisionWriter.AddChange(changes, "HTML", "", current.HtmlContent);
            }
            else
            {
                ContentRevisionWriter.AddChange(changes, "Tên", before.Value.Name, current.Name);
                ContentRevisionWriter.AddChange(changes, "Thứ tự", before.Value.Order.ToString(), current.DisplayOrder.ToString());
                ContentRevisionWriter.AddChange(changes, "HTML", before.Value.Html, current.HtmlContent);
            }

            var page = current.PageId == null
                ? null
                : await _db.SitePages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == current.PageId);
            var place = ContentRevisionWriter.Place(page);
            _revisions.Add(User, action, place.Title, place.Slug, current.PageId, current.Id, current.Name, changes);
        }
    }
}
