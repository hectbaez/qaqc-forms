using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QaqcForms.Data;

namespace QaqcForms.Pages.Account;

public class LoginModel : PageModel
{
    readonly AppDb _db;
    public LoginModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string username, string password, string? returnUrl)
    {
        username = (username ?? "").Trim();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        if (user == null || !user.IsActive || !PasswordHelper.Verify(password ?? "", user.PasswordHash))
        {
            Error = "Usuario o contraseña incorrectos.";
            ReturnUrl = returnUrl;
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
        };
        if (user.IsAdmin) claims.Add(new Claim("admin", "1"));

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl) : RedirectToPage("/Index");
    }
}
