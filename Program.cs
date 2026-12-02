using Microsoft.AspNetCore.Authentication.Cookies;
using QaqcForms.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<JsonStore>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Denied";
        o.ExpireTimeSpan = TimeSpan.FromHours(12);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

builder.Services.AddAuthorization(o =>
    o.AddPolicy("Admin", p => p.RequireClaim("admin", "1")));

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToPage("/Account/Login");
    o.Conventions.AllowAnonymousToPage("/Account/Denied");
    o.Conventions.AuthorizeFolder("/Admin", "Admin");
});

var app = builder.Build();

// Carga los JSON al arrancar (falla rápido si hay un JSON inválido)
app.Services.GetRequiredService<JsonStore>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Account/Denied");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
