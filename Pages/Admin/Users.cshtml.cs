using Microsoft.AspNetCore.Mvc.RazorPages;
using QaqcForms.Data;

namespace QaqcForms.Pages.Admin;

public class UsersModel : PageModel
{
    readonly JsonStore _db;
    public UsersModel(JsonStore db) => _db = db;
    public List<AppUser> Items { get; set; } = new();
    public void OnGet() => Items = _db.GetUsers();
}
