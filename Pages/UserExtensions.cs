using System.Security.Claims;
using QaqcForms.Data;

namespace QaqcForms.Pages;

public static class UserExtensions
{
    public static int UserId(this ClaimsPrincipal u) => int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public static bool IsAdminUser(this ClaimsPrincipal u) => u.HasClaim("admin", "1");

    /// <summary>Formularios que el usuario tiene permitido llenar (admin: todos).</summary>
    public static List<FormKind> AllowedKinds(this JsonStore store, ClaimsPrincipal u)
    {
        if (u.IsAdminUser()) return Enum.GetValues<FormKind>().ToList();
        var user = store.GetUser(u.UserId());
        return user is { IsActive: true } ? user.Forms.Distinct().ToList() : new();
    }
}
