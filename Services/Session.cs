using Microsoft.JSInterop;
using QaqcForms.Data;

namespace QaqcForms.Services;

/// <summary>Sesión del usuario actual (se recuerda en localStorage). Solo para pruebas: no es seguridad real.</summary>
public class Session
{
    const string Key = "qaqc.session";
    readonly DataStore _db;
    readonly IJSRuntime _js;
    public AppUser? User { get; private set; }
    public bool IsAdmin => User?.IsAdmin == true;
    bool _restored;

    public Session(DataStore db, IJSRuntime js) { _db = db; _js = js; }

    /// <summary>Carga los datos y restaura la sesión guardada. Llamar al iniciar cada página.</summary>
    public async Task InitAsync()
    {
        await _db.EnsureLoaded();
        if (_restored) return;
        _restored = true;
        var id = await _js.InvokeAsync<string?>("localStorage.getItem", Key);
        if (int.TryParse(id, out var uid))
        {
            var u = _db.GetUser(uid);
            if (u is { IsActive: true }) User = u;
        }
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        await _db.EnsureLoaded();
        var u = _db.GetUserByName(username ?? "");
        if (u == null || !u.IsActive || string.IsNullOrEmpty(u.Password) || u.Password != password) return false;
        User = u;
        await _js.InvokeVoidAsync("localStorage.setItem", Key, u.Id.ToString());
        return true;
    }

    public async Task LogoutAsync()
    {
        User = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", Key);
    }

    /// <summary>Formularios que el usuario puede llenar (admin: todos).</summary>
    public List<FormKind> AllowedKinds()
    {
        if (User == null) return new();
        if (User.IsAdmin) return Enum.GetValues<FormKind>().ToList();
        var fresh = _db.GetUser(User.Id);
        return fresh is { IsActive: true } ? fresh.Forms.Distinct().ToList() : new();
    }
}
