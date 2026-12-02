using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using QaqcForms.Data;

namespace QaqcForms.Pages;

public static class UserExtensions
{
    public static int UserId(this ClaimsPrincipal u) => int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public static bool IsAdminUser(this ClaimsPrincipal u) => u.HasClaim("admin", "1");

    /// <summary>Formularios que el usuario tiene permitido llenar (admin: todos).</summary>
    public static async Task<List<FormKind>> AllowedKinds(this AppDb db, ClaimsPrincipal u)
    {
        if (u.IsAdminUser()) return Enum.GetValues<FormKind>().ToList();
        var id = u.UserId();
        return await db.UserFormPermissions.Where(p => p.UserId == id).Select(p => p.Kind).ToListAsync();
    }
}
