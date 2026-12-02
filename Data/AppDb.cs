using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace QaqcForms.Data;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserFormPermission> UserFormPermissions => Set<UserFormPermission>();
    public DbSet<FormSubmission> Submissions => Set<FormSubmission>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        b.Entity<UserFormPermission>().HasIndex(p => new { p.UserId, p.Kind }).IsUnique();
        b.Entity<FormSubmission>().HasOne(s => s.CreatedBy).WithMany().HasForeignKey(s => s.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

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

public static class DbSeeder
{
    /// <summary>Crea la BD y un administrador inicial si no existe ninguno.</summary>
    public static void Init(AppDb db, IConfiguration cfg, ILogger logger, string contentRoot)
    {
        // Pruebas: con SeedData:ResetOnStart=true la BD se recrea en cada arranque desde el JSON.
        if (cfg.GetValue<bool>("SeedData:ResetOnStart")) db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        if (db.Users.Any()) return;

        var seedFile = Path.Combine(contentRoot, cfg["SeedData:Path"] ?? "Data/seed.json");
        if (cfg.GetValue("SeedData:Enabled", true) && File.Exists(seedFile))
        {
            LoadFromJson(db, seedFile, logger);
            return;
        }

        var pwd = cfg["SeedAdmin:Password"];
        var generated = string.IsNullOrWhiteSpace(pwd);
        if (generated) pwd = Convert.ToBase64String(RandomNumberGenerator.GetBytes(9)).Replace('/', 'x').Replace('+', 'y');

        db.Users.Add(new AppUser
        {
            Username = cfg["SeedAdmin:Username"] ?? "admin",
            FullName = "Administrador",
            IsAdmin = true,
            PasswordHash = PasswordHelper.Hash(pwd!)
        });
        db.SaveChanges();
        if (generated)
            logger.LogWarning("Usuario administrador creado: '{User}' con contraseña temporal: {Pwd}  (cámbiala desde Admin > Usuarios)",
                cfg["SeedAdmin:Username"] ?? "admin", pwd);
    }

    // ---- Datos de prueba estáticos (Data/seed.json) ----
    class SeedFile
    {
        public List<SeedUser> Users { get; set; } = new();
        public List<SeedSubmission> Submissions { get; set; } = new();
    }
    class SeedUser
    {
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Password { get; set; } = "";
        public bool IsAdmin { get; set; }
        public bool IsActive { get; set; } = true;
        public List<FormKind> Forms { get; set; } = new();
    }
    class SeedSubmission
    {
        public FormKind Kind { get; set; }
        public SubmissionStatus Status { get; set; }
        public string CreatedBy { get; set; } = "";
        public string? ProjectName { get; set; }
        public string? ProjectNumber { get; set; }
        public string? EquipmentId { get; set; }
        public string? FormDate { get; set; }
        public double? Lat { get; set; }
        public double? Lng { get; set; }
        public double? Accuracy { get; set; }
        public System.Text.Json.JsonElement Data { get; set; }
    }

    static void LoadFromJson(AppDb db, string file, ILogger logger)
    {
        var opt = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };
        var seed = System.Text.Json.JsonSerializer.Deserialize<SeedFile>(File.ReadAllText(file), opt) ?? new();

        var users = new Dictionary<string, AppUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in seed.Users)
        {
            var user = new AppUser
            {
                Username = u.Username, FullName = u.FullName, IsAdmin = u.IsAdmin, IsActive = u.IsActive,
                PasswordHash = PasswordHelper.Hash(u.Password)
            };
            foreach (var k in u.Forms.Distinct()) user.Permissions.Add(new UserFormPermission { Kind = k });
            db.Users.Add(user);
            users[u.Username] = user;
        }

        foreach (var s in seed.Submissions)
        {
            if (!users.TryGetValue(s.CreatedBy, out var owner)) continue;
            var now = DateTime.UtcNow;
            db.Submissions.Add(new FormSubmission
            {
                Kind = s.Kind, Status = s.Status, CreatedBy = owner,
                ProjectName = s.ProjectName ?? "", ProjectNumber = s.ProjectNumber ?? "", EquipmentId = s.EquipmentId ?? "",
                FormDate = DateOnly.TryParse(s.FormDate, out var d) ? d : null,
                StartLat = s.Lat, StartLng = s.Lng, StartAccuracyM = s.Accuracy, StartCapturedUtc = s.Lat != null ? now : null,
                EndLat = s.Lat, EndLng = s.Lng, EndAccuracyM = s.Accuracy, EndCapturedUtc = s.Lat != null ? now : null,
                CreatedUtc = now, UpdatedUtc = now,
                SubmittedUtc = s.Status == SubmissionStatus.Submitted ? now : null,
                DataJson = s.Data.ValueKind == System.Text.Json.JsonValueKind.Object ? s.Data.GetRawText() : "{}"
            });
        }
        db.SaveChanges();
        logger.LogInformation("Datos de prueba cargados desde {File}: {U} usuarios, {S} formularios", file, seed.Users.Count, seed.Submissions.Count);
    }
}
