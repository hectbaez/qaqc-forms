using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QaqcForms.Data;

namespace QaqcForms.Pages;

public class IndexModel : PageModel
{
    readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    public List<FormKind> Allowed { get; set; } = new();
    public List<FormSubmission> Items { get; set; } = new();

    public async Task OnGetAsync()
    {
        Allowed = await _db.AllowedKinds(User);
        var q = _db.Submissions.Include(s => s.CreatedBy).AsQueryable();
        if (!User.IsAdminUser()) { var id = User.UserId(); q = q.Where(s => s.CreatedById == id); }
        Items = await q.OrderByDescending(s => s.UpdatedUtc).Take(200).ToListAsync();
    }
}
