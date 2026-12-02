using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QaqcForms.Data;

namespace QaqcForms.Pages.Admin;

public class UsersModel : PageModel
{
    readonly AppDb _db;
    public UsersModel(AppDb db) => _db = db;
    public List<AppUser> Items { get; set; } = new();
    public async Task OnGetAsync() =>
        Items = await _db.Users.Include(u => u.Permissions).OrderBy(u => u.Username).ToListAsync();
}
