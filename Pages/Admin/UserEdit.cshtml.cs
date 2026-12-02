using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QaqcForms.Data;

namespace QaqcForms.Pages.Admin;

public class UserEditModel : PageModel
{
    readonly JsonStore _db;
    public UserEditModel(JsonStore db) => _db = db;

    public int? Id { get; set; }
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; } = true;
    public List<int> Kinds { get; set; } = new();
    public string? Error { get; set; }

    public IActionResult OnGet(int? id)
    {
        Id = id;
        if (id == null) return Page();
        var u = _db.GetUser(id.Value);
        if (u == null) return NotFound();
        Username = u.Username; FullName = u.FullName; IsAdmin = u.IsAdmin; IsActive = u.IsActive;
        Kinds = u.Forms.Select(k => (int)k).ToList();
        return Page();
    }

    public IActionResult OnPost(int? id, string username, string fullName, string? password,
        bool isAdmin, bool isActive, List<int> kinds)
    {
        Id = id; Username = (username ?? "").Trim(); FullName = (fullName ?? "").Trim();
        IsAdmin = isAdmin; IsActive = isActive; Kinds = kinds ?? new();

        if (Username.Length == 0 || FullName.Length == 0) { Error = "Usuario y nombre son obligatorios."; return Page(); }
        if (!string.IsNullOrEmpty(password) && password.Length < 8) { Error = "La contraseña debe tener al menos 8 caracteres."; return Page(); }
        if (id == null && string.IsNullOrEmpty(password)) { Error = "La contraseña es obligatoria para un usuario nuevo."; return Page(); }
        var existing = _db.GetUserByName(Username);
        if (existing != null && existing.Id != id) { Error = "Ese nombre de usuario ya existe."; return Page(); }

        AppUser u;
        if (id == null) u = new AppUser();
        else
        {
            u = _db.GetUser(id.Value)!;
            if (u == null) return NotFound();
            // Evita que el administrador se quite el acceso a sí mismo y deje el sistema sin admin.
            if (u.Id == User.UserId() && (!isAdmin || !isActive))
            { Error = "No puedes quitarte el rol de administrador ni desactivarte a ti mismo."; return Page(); }
        }

        u.Username = Username; u.FullName = FullName; u.IsAdmin = isAdmin; u.IsActive = isActive;
        if (!string.IsNullOrEmpty(password)) { u.PasswordHash = PasswordHelper.Hash(password); u.Password = null; }
        u.Forms = Kinds.Distinct().Where(k => Enum.IsDefined(typeof(FormKind), k)).Select(k => (FormKind)k).ToList();

        _db.SaveUser(u);
        return RedirectToPage("Users");
    }
}
