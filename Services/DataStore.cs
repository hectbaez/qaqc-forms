using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using QaqcForms.Data;

namespace QaqcForms.Services;

/// <summary>
/// "Base de datos" de pruebas para el sitio estático. Los datos iniciales vienen de
/// wwwroot/data/users.json y submissions.json; los cambios se guardan en el localStorage
/// del navegador (no se comparten entre dispositivos). Se puede restablecer y exportar a JSON.
/// </summary>
public class DataStore
{
    const string UsersKey = "qaqc.users", SubsKey = "qaqc.submissions";

    public static readonly JsonSerializerOptions Opt = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    readonly HttpClient _http;
    readonly IJSRuntime _js;
    List<AppUser> _users = new();
    List<FormSubmission> _subs = new();
    Task? _loading;

    public DataStore(HttpClient http, IJSRuntime js) { _http = http; _js = js; }

    public Task EnsureLoaded() => _loading ??= LoadAsync();

    async Task LoadAsync()
    {
        var u = await _js.InvokeAsync<string?>("localStorage.getItem", UsersKey);
        var s = await _js.InvokeAsync<string?>("localStorage.getItem", SubsKey);
        if (!string.IsNullOrWhiteSpace(u) && !string.IsNullOrWhiteSpace(s))
        {
            try
            {
                _users = JsonSerializer.Deserialize<List<AppUser>>(u, Opt) ?? new();
                _subs = JsonSerializer.Deserialize<List<FormSubmission>>(s, Opt) ?? new();
                return;
            }
            catch (JsonException) { /* datos locales dañados: se vuelve a cargar el JSON original */ }
        }
        await LoadFromFilesAsync();
    }

    async Task LoadFromFilesAsync()
    {
        _users = await _http.GetFromJsonAsync<List<AppUser>>("data/users.json", Opt) ?? new();
        _subs = await _http.GetFromJsonAsync<List<FormSubmission>>("data/submissions.json", Opt) ?? new();
        await PersistAsync();
    }

    /// <summary>Descarta los cambios locales y vuelve a los JSON originales del sitio.</summary>
    public async Task ResetAsync()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", UsersKey);
        await _js.InvokeVoidAsync("localStorage.removeItem", SubsKey);
        await LoadFromFilesAsync();
    }

    public string ExportUsers() => JsonSerializer.Serialize(_users, Opt);
    public string ExportSubmissions() => JsonSerializer.Serialize(_subs, Opt);

    async Task PersistAsync()
    {
        await _js.InvokeVoidAsync("localStorage.setItem", UsersKey, ExportUsers());
        await _js.InvokeVoidAsync("localStorage.setItem", SubsKey, ExportSubmissions());
    }

    // ---------- Usuarios ----------
    public List<AppUser> GetUsers() => _users.Select(u => Clone(u)!).OrderBy(u => u.Username).ToList();
    public AppUser? GetUser(int id) => Clone(_users.FirstOrDefault(u => u.Id == id));
    public AppUser? GetUserByName(string name) =>
        Clone(_users.FirstOrDefault(u => u.Username.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)));

    public async Task SaveUserAsync(AppUser u)
    {
        if (u.Id == 0) u.Id = _users.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;
        var copy = Clone(u)!;
        var i = _users.FindIndex(x => x.Id == u.Id);
        if (i >= 0) _users[i] = copy; else _users.Add(copy);
        await PersistAsync();
    }

    // ---------- Formularios ----------
    public List<FormSubmission> GetSubmissions() => _subs.Select(s => Clone(s)!).ToList();
    public FormSubmission? GetSubmission(int id) => Clone(_subs.FirstOrDefault(s => s.Id == id));

    public async Task SaveSubmissionAsync(FormSubmission s)
    {
        if (s.Id == 0) s.Id = _subs.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;
        var copy = Clone(s)!;
        var i = _subs.FindIndex(x => x.Id == s.Id);
        if (i >= 0) _subs[i] = copy; else _subs.Add(copy);
        await PersistAsync();
    }

    static T? Clone<T>(T? v) where T : class =>
        v == null ? null : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, Opt), Opt);
}
