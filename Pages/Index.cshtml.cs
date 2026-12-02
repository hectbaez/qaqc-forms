using Microsoft.AspNetCore.Mvc.RazorPages;
using QaqcForms.Data;

namespace QaqcForms.Pages;

public class IndexModel : PageModel
{
    readonly JsonStore _db;
    public IndexModel(JsonStore db) => _db = db;

    public List<FormKind> Allowed { get; set; } = new();
    public List<FormSubmission> Items { get; set; } = new();

    public void OnGet()
    {
        Allowed = _db.AllowedKinds(User);
        IEnumerable<FormSubmission> q = _db.GetSubmissions();
        if (!User.IsAdminUser()) { var id = User.UserId(); q = q.Where(s => s.CreatedById == id); }
        Items = q.OrderByDescending(s => s.UpdatedUtc).Take(200).ToList();
    }
}
