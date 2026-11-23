using System.Collections.Generic;
using System.Threading.Tasks;
using BravoWeb.Data;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BravoWeb.Pages.Admin.Fragments
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly ContentRevisionWriter _revisions;

        public IndexModel(AppDbContext db, ContentRevisionWriter revisions)
        {
            _db = db;
            _revisions = revisions;
        }

        public IList<ContentFragment> Fragments { get; private set; } = new List<ContentFragment>();

        public async Task OnGetAsync()
        {
            Fragments = await _db.ContentFragments
                .AsNoTracking()
                .OrderBy(f => f.DisplayOrder)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var item = await _db.ContentFragments.FindAsync(id);
            if (item != null)
            {
                var page = item.PageId == null
                    ? null
                    : await _db.SitePages.AsNoTracking().FirstOrDefaultAsync(p => p.Id == item.PageId);
                var place = ContentRevisionWriter.Place(page);
                var changes = new List<FieldChange>();
                ContentRevisionWriter.AddChange(changes, "Tên", item.Name, "");
                ContentRevisionWriter.AddChange(changes, "HTML", item.HtmlContent, "");
                _revisions.Add(User, "Xóa", place.Title, place.Slug, item.PageId, item.Id, item.Name, changes);
                _db.ContentFragments.Remove(item);
                await _db.SaveChangesAsync();
            }
            return RedirectToPage();
        }
    }
}
