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

        public EditModel(AppDbContext db) => _db = db;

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

            if (Fragment.Id == 0)
            {
                Fragment.CreatedAt = DateTime.UtcNow;
                Fragment.CreatedById = User.GetUserId();
                _db.ContentFragments.Add(Fragment);
            }
            else
            {
                var existing = await _db.ContentFragments.FindAsync(Fragment.Id);
                if (existing == null) return NotFound();

                existing.Name = Fragment.Name;
                existing.HtmlContent = Fragment.HtmlContent;
                existing.DisplayOrder = Fragment.DisplayOrder;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedById = User.GetUserId();
            }

            await _db.SaveChangesAsync();
            return RedirectToPage("./Index");
        }
    }
}
