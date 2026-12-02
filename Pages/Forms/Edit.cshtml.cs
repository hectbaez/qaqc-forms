using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using QaqcForms.Data;

namespace QaqcForms.Pages.Forms;

public class HeaderVm
{
    public string? ProjectName { get; set; }
    public string? ProjectNumber { get; set; }
    public string? EquipmentId { get; set; }
    public string? FormDate { get; set; }
}

public class GeoVm
{
    public double? StartLat { get; set; }
    public double? StartLng { get; set; }
    public double? StartAcc { get; set; }
    public double? EndLat { get; set; }
    public double? EndLng { get; set; }
    public double? EndAcc { get; set; }
}

public class EditModel : PageModel
{
    readonly AppDb _db;
    public EditModel(AppDb db) => _db = db;

    public int? Id { get; set; }
    public FormKind Kind { get; set; }
    public SubmissionStatus Status { get; set; }
    public bool ReadOnly => Status == SubmissionStatus.Submitted;
    public bool CanReopen => ReadOnly && User.IsAdminUser();
    public string? Error { get; set; }
    public string? CreatedByName { get; set; }

    [BindProperty] public HeaderVm Header { get; set; } = new();
    [BindProperty] public GeoVm Geo { get; set; } = new();
    [BindProperty] public TorqueData Torque { get; set; } = new();
    [BindProperty] public MeggerData Megger { get; set; } = new();
    [BindProperty] public PtpData Ptp { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id, int? kind)
    {
        if (id == null)
        {
            if (kind == null || !Enum.IsDefined(typeof(FormKind), kind.Value)) return NotFound();
            Kind = (FormKind)kind.Value;
            if (!(await _db.AllowedKinds(User)).Contains(Kind)) return Forbid();
            Header.FormDate = DateTime.Today.ToString("yyyy-MM-dd");
            SeedRows();
            return Page();
        }

        var s = await _db.Submissions.Include(x => x.CreatedBy).FirstOrDefaultAsync(x => x.Id == id);
        if (s == null) return NotFound();
        if (!User.IsAdminUser() && s.CreatedById != User.UserId()) return Forbid();
        Load(s);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id, int? kind, string op)
    {
        FormSubmission s;
        if (id == null)
        {
            if (kind == null || !Enum.IsDefined(typeof(FormKind), kind.Value)) return NotFound();
            Kind = (FormKind)kind.Value;
            if (!(await _db.AllowedKinds(User)).Contains(Kind)) return Forbid();
            s = new FormSubmission { Kind = Kind, CreatedById = User.UserId() };
            _db.Submissions.Add(s);
        }
        else
        {
            var found = await _db.Submissions.Include(x => x.CreatedBy).FirstOrDefaultAsync(x => x.Id == id);
            if (found == null) return NotFound();
            s = found;
            Kind = s.Kind;
            if (!User.IsAdminUser() && s.CreatedById != User.UserId()) return Forbid();
            if (!(await _db.AllowedKinds(User)).Contains(Kind)) return Forbid();
            if (s.Status == SubmissionStatus.Submitted) return Forbid(); // un formulario enviado no se edita
        }

        // --- Coordenadas ---
        if (s.StartLat == null && Geo.StartLat != null && Geo.StartLng != null)
        {
            s.StartLat = Geo.StartLat; s.StartLng = Geo.StartLng; s.StartAccuracyM = Geo.StartAcc;
            s.StartCapturedUtc = DateTime.UtcNow;
        }
        if (Geo.EndLat != null && Geo.EndLng != null)
        {
            s.EndLat = Geo.EndLat; s.EndLng = Geo.EndLng; s.EndAccuracyM = Geo.EndAcc;
            s.EndCapturedUtc = DateTime.UtcNow;
        }
        if (!ValidCoords(s.StartLat, s.StartLng) && s.StartLat != null) { s.StartLat = s.StartLng = null; }
        if (!ValidCoords(s.EndLat, s.EndLng) && s.EndLat != null) { s.EndLat = s.EndLng = null; }

        var submitting = op == "submit";
        if (submitting && (s.EndLat == null || s.EndLng == null))
        {
            Error = "No se pudieron capturar las coordenadas. Activa la ubicación del dispositivo y vuelve a intentar.";
            ReloadAfterError(s);
            return Page();
        }
        if (submitting && string.IsNullOrWhiteSpace(Header.EquipmentId))
        {
            Error = "El equipo (Equipment ID / Equip. Name) es obligatorio para enviar.";
            ReloadAfterError(s);
            return Page();
        }

        // --- Cabecera común ---
        s.ProjectName = Header.ProjectName?.Trim() ?? "";
        s.ProjectNumber = Header.ProjectNumber?.Trim() ?? "";
        s.EquipmentId = Header.EquipmentId?.Trim() ?? "";
        s.FormDate = DateOnly.TryParse(Header.FormDate, out var d) ? d : null;

        // --- Contenido específico ---
        switch (Kind)
        {
            case FormKind.Torque:
                Torque.Rows = Torque.Rows.Where(r => !IsEmpty(r)).ToList();
                s.WriteData(Torque); break;
            case FormKind.Megger:
                Megger.Rows = Megger.Rows.Where(r => !IsEmpty(r)).ToList();
                s.WriteData(Megger); break;
            case FormKind.Ptp:
                s.WriteData(Ptp); break;
        }

        s.UpdatedUtc = DateTime.UtcNow;
        if (submitting) { s.Status = SubmissionStatus.Submitted; s.SubmittedUtc = DateTime.UtcNow; }

        await _db.SaveChangesAsync();
        return submitting ? RedirectToPage("/Index") : RedirectToPage(new { id = s.Id });
    }

    public async Task<IActionResult> OnPostReopenAsync(int id)
    {
        if (!User.IsAdminUser()) return Forbid();
        var s = await _db.Submissions.FindAsync(id);
        if (s == null) return NotFound();
        s.Status = SubmissionStatus.Draft; s.SubmittedUtc = null; s.UpdatedUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    // ---------- helpers ----------
    static bool ValidCoords(double? lat, double? lng) =>
        lat is >= -90 and <= 90 && lng is >= -180 and <= 180;

    static bool IsEmpty(object row) =>
        row.GetType().GetProperties().All(p => string.IsNullOrWhiteSpace(p.GetValue(row) as string));

    void SeedRows()
    {
        if (Kind == FormKind.Torque) for (int i = 0; i < 6; i++) Torque.Rows.Add(new TorqueRow());
        if (Kind == FormKind.Megger) for (int i = 0; i < 6; i++) Megger.Rows.Add(new MeggerRow());
    }

    void Load(FormSubmission s)
    {
        Id = s.Id; Kind = s.Kind; Status = s.Status; CreatedByName = s.CreatedBy?.FullName;
        Header = new HeaderVm
        {
            ProjectName = s.ProjectName, ProjectNumber = s.ProjectNumber, EquipmentId = s.EquipmentId,
            FormDate = s.FormDate?.ToString("yyyy-MM-dd")
        };
        Geo = new GeoVm
        {
            StartLat = s.StartLat, StartLng = s.StartLng, StartAcc = s.StartAccuracyM,
            EndLat = s.EndLat, EndLng = s.EndLng, EndAcc = s.EndAccuracyM
        };
        switch (s.Kind)
        {
            case FormKind.Torque: Torque = s.ReadData<TorqueData>(); break;
            case FormKind.Megger: Megger = s.ReadData<MeggerData>(); break;
            case FormKind.Ptp: Ptp = s.ReadData<PtpData>(); break;
        }
        if (Torque.Rows.Count == 0 && Kind == FormKind.Torque) SeedRows();
        if (Megger.Rows.Count == 0 && Kind == FormKind.Megger) SeedRows();
    }

    void ReloadAfterError(FormSubmission s)
    {
        Id = s.Id == 0 ? null : s.Id; Status = SubmissionStatus.Draft;
        // Evita que EF guarde el registro nuevo al no haberse llamado SaveChanges: se descarta el tracking.
        if (s.Id == 0) _db.Entry(s).State = EntityState.Detached;
        if (Kind == FormKind.Torque && Torque.Rows.Count == 0) SeedRows();
        if (Kind == FormKind.Megger && Megger.Rows.Count == 0) SeedRows();
    }
}

