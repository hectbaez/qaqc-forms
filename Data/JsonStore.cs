using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QaqcForms.Data;

public static class PasswordHelper
{
    const int Iterations = 210_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var it)) return false;
        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, it, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

/// <summary>
/// "Base de datos" de pruebas: guarda todo en archivos JSON (users.json, submissions.json)
/// dentro de la carpeta configurada en JsonDb:Path (por defecto Data/db).
/// Pensado SOLO para pruebas: un único proceso, sin transacciones.
/// Los métodos Get* devuelven copias; los cambios solo se aplican al llamar Save*.
/// </summary>
public class JsonStore
{
    static readonly JsonSerializerOptions Opt = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    readonly object _lock = new();
    readonly string _dir;
    List<AppUser> _users;
    List<FormSubmission> _subs;

    public string Directory => _dir;

    public JsonStore(IConfiguration cfg, IWebHostEnvironment env, ILogger<JsonStore> log)
    {
        var rel = cfg["JsonDb:Path"] ?? "Data/db";
        _dir = Path.IsPathRooted(rel) ? rel : Path.Combine(env.ContentRootPath, rel);
        System.IO.Directory.CreateDirectory(_dir);

        _users = Read<AppUser>("users.json");
        _subs = Read<FormSubmission>("submissions.json");

        // Ids faltantes y contraseñas en texto plano (solo pruebas) -> hash en memoria
        var nextU = _users.Select(u => u.Id).DefaultIfEmpty(0).Max() + 1;
        foreach (var u in _users)
        {
            if (u.Id == 0) u.Id = nextU++;
            if (string.IsNullOrEmpty(u.PasswordHash) && !string.IsNullOrEmpty(u.Password))
                u.PasswordHash = PasswordHelper.Hash(u.Password);
        }
        var nextS = _subs.Select(s => s.Id).DefaultIfEmpty(0).Max() + 1;
        foreach (var s in _subs)
            if (s.Id == 0) s.Id = nextS++;

        if (_users.Count == 0)
        {
            var pwd = cfg["SeedAdmin:Password"];
            var generated = string.IsNullOrWhiteSpace(pwd);
            if (generated) pwd = Convert.ToBase64String(RandomNumberGenerator.GetBytes(9)).Replace('/', 'x').Replace('+', 'y');
            _users.Add(new AppUser
            {
                Id = 1, Username = cfg["SeedAdmin:Username"] ?? "admin", FullName = "Administrador",
                IsAdmin = true, PasswordHash = PasswordHelper.Hash(pwd!)
            });
            WriteUsers();
            if (generated)
                log.LogWarning("Usuario administrador creado: '{User}' con contraseña temporal: {Pwd}", _users[0].Username, pwd);
        }
        log.LogInformation("JsonStore en {Dir}: {U} usuarios, {S} formularios", _dir, _users.Count, _subs.Count);
    }

    // ---------- Usuarios ----------
    public List<AppUser> GetUsers() { lock (_lock) return _users.Select(Clone).OrderBy(u => u.Username).ToList(); }
    public AppUser? GetUser(int id) { lock (_lock) return Clone(_users.FirstOrDefault(u => u.Id == id)); }
    public AppUser? GetUserByName(string name)
    { lock (_lock) return Clone(_users.FirstOrDefault(u => u.Username.Equals(name, StringComparison.OrdinalIgnoreCase))); }

    public void SaveUser(AppUser u)
    {
        lock (_lock)
        {
            if (u.Id == 0) u.Id = _users.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;
            var i = _users.FindIndex(x => x.Id == u.Id);
            var copy = Clone(u)!;
            if (i >= 0) _users[i] = copy; else _users.Add(copy);
            WriteUsers();
        }
    }

    // ---------- Formularios ----------
    public List<FormSubmission> GetSubmissions() { lock (_lock) return _subs.Select(Clone).ToList()!; }
    public FormSubmission? GetSubmission(int id) { lock (_lock) return Clone(_subs.FirstOrDefault(s => s.Id == id)); }

    public void SaveSubmission(FormSubmission s)
    {
        lock (_lock)
        {
            if (s.Id == 0) s.Id = _subs.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1;
            var i = _subs.FindIndex(x => x.Id == s.Id);
            var copy = Clone(s)!;
            if (i >= 0) _subs[i] = copy; else _subs.Add(copy);
            WriteSubs();
        }
    }

    // ---------- E/S ----------
    List<T> Read<T>(string file)
    {
        var path = Path.Combine(_dir, file);
        if (!File.Exists(path)) return new();
        return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), Opt) ?? new();
    }

    void WriteUsers() => Write("users.json", _users);
    void WriteSubs() => Write("submissions.json", _subs);

    void Write<T>(string file, List<T> data)
    {
        var path = Path.Combine(_dir, file);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data, Opt));
        File.Move(tmp, path, overwrite: true);
    }

    static T? Clone<T>(T? v) where T : class =>
        v == null ? null : JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, Opt), Opt);
}
