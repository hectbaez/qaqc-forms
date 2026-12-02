using System.Text.Json;

namespace QaqcForms.Data;

public enum FormKind
{
    Torque = 1,   // Form-QAQC-04 Rev 2.0
    Megger = 2,   // Form-QAQC-03 Rev 1.0
    Ptp = 3       // Form-QAQC-02 Rev 1.0
}

public static class FormKinds
{
    public record Info(FormKind Kind, string Name, string DocRef);

    public static readonly Info[] All =
    {
        new(FormKind.Torque, "Reporte de Torque (Torque Report)", "Form-QAQC-04 Rev. 2.0"),
        new(FormKind.Megger, "Prueba de Resistencia de Aislamiento (Megger)", "Form-QAQC-03 Rev. 1.0"),
        new(FormKind.Ptp,    "Verificación de Continuidad (Point to Point)", "Form-QAQC-02 Rev. 1.0"),
    };

    public static Info Get(FormKind k) => All.First(x => x.Kind == k);
}

public enum SubmissionStatus { Draft = 0, Submitted = 1 }

public class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    /// <summary>Hash PBKDF2. Si está vacío y hay <see cref="Password"/>, se calcula al cargar.</summary>
    public string PasswordHash { get; set; } = "";
    /// <summary>Solo para pruebas: contraseña en texto plano escrita a mano en users.json.</summary>
    public string? Password { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Formularios que puede llenar (el admin puede todos).</summary>
    public List<FormKind> Forms { get; set; } = new();
}

public class FormSubmission
{
    public int Id { get; set; }
    public FormKind Kind { get; set; }
    public SubmissionStatus Status { get; set; }

    public string ProjectName { get; set; } = "";
    public string ProjectNumber { get; set; } = "";
    /// <summary>Equipment ID / Equip. Name</summary>
    public string EquipmentId { get; set; } = "";
    public DateOnly? FormDate { get; set; }

    // Coordenadas al abrir el formulario
    public double? StartLat { get; set; }
    public double? StartLng { get; set; }
    public double? StartAccuracyM { get; set; }
    public DateTime? StartCapturedUtc { get; set; }

    // Coordenadas al guardar / enviar
    public double? EndLat { get; set; }
    public double? EndLng { get; set; }
    public double? EndAccuracyM { get; set; }
    public DateTime? EndCapturedUtc { get; set; }

    public int CreatedById { get; set; }
    public string CreatedByName { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedUtc { get; set; }

    /// <summary>Contenido específico de cada formulario (objeto JSON; ver TorqueData / MeggerData / PtpData).</summary>
    public JsonElement Data { get; set; } = JsonSerializer.SerializeToElement(new { });

    public T ReadData<T>() where T : new() =>
        Data.ValueKind == JsonValueKind.Object ? (Data.Deserialize<T>() ?? new T()) : new T();
    public void WriteData<T>(T data) => Data = JsonSerializer.SerializeToElement(data);
}

// ---------- Contenido de cada formulario ----------

public class SignOff
{
    public string? Name { get; set; }
    public string? Date { get; set; }
}

// Form-QAQC-04 TORQUE
public class TorqueRow
{
    public string? ConductorSpec { get; set; }   // 1 Phase,2 Ground,3 Neutral,4 Ground Jumper,5 Bldg Ground
    public string? TorqueSource { get; set; }    // 1..5
    public string? WireSets { get; set; }
    public string? WireSize { get; set; }
    public string? ItemTorque { get; set; }      // Nombre del breaker según plano
    public string? BoltSize { get; set; }
    public string? SetScrewSize { get; set; }
    public string? ConnectionType { get; set; }  // 1 Compression Lug, 2 Mech Lug
    public string? Quantity { get; set; }
    public string? TorqueValue { get; set; }
    public string? TorquePainted { get; set; }   // Yes / No
}

public class TorqueData
{
    public string? Location { get; set; }
    public string? ToolManufacturer { get; set; }
    public string? ToolModel { get; set; }
    public string? ToolSerial { get; set; }
    public string? ToolCalDate { get; set; }
    public List<TorqueRow> Rows { get; set; } = new();
    public string? Comments { get; set; }
    public SignOff Installer { get; set; } = new();
    public SignOff Foreman { get; set; } = new();
    public SignOff QaQcTech { get; set; } = new();
    public SignOff Superintendent { get; set; } = new();
}

// Form-QAQC-03 MEGGER
public class MeggerRow
{
    public string? FeederTag { get; set; }
    public string? CableSize { get; set; }
    public string? FromEquipment { get; set; }
    public string? ToEquipment { get; set; }
    public string? PgA { get; set; }
    public string? PgB { get; set; }
    public string? PgC { get; set; }
    public string? PpAB { get; set; }
    public string? PpBC { get; set; }
    public string? PpCA { get; set; }
    public string? PnNA { get; set; }
    public string? PnNB { get; set; }
    public string? PnNC { get; set; }
    public string? PnNG { get; set; }
    public string? Units { get; set; }
}

public class MeggerData
{
    public string? InsulationTester { get; set; }
    public string? TesterManufacturer { get; set; }
    public string? TesterModel { get; set; }
    public string? TesterSerial { get; set; }
    public string? TesterCalDate { get; set; }
    public List<MeggerRow> Rows { get; set; } = new();
    public SignOff Tester { get; set; } = new();
    public SignOff Foreman { get; set; } = new();
    public SignOff QaQcManager { get; set; } = new();
    public SignOff Superintendent { get; set; } = new();
}

// Form-QAQC-02 PTP
public class PtpData
{
    public string? TesterInfo { get; set; }     // Manufacture / Model / Serial
    public string? TesterCalDate { get; set; }
    public string? FedFrom { get; set; }
    public string? EmerFedFrom { get; set; }

    // "YES" | "NO" | "NA"
    public string? LockoutReview { get; set; }
    public string? LockoutComments { get; set; }
    public string? MatchesOneLine { get; set; }
    public string? MatchesOneLineComments { get; set; }

    public bool PhasePhaseAB { get; set; }
    public bool PhasePhaseBC { get; set; }
    public bool PhasePhaseCA { get; set; }
    public string? PhasePhaseComments { get; set; }
    public bool PhaseNeutralAN { get; set; }
    public bool PhaseNeutralBN { get; set; }
    public bool PhaseNeutralCN { get; set; }
    public string? PhaseNeutralComments { get; set; }
    public bool PhaseGroundAG { get; set; }
    public bool PhaseGroundBG { get; set; }
    public bool PhaseGroundCG { get; set; }
    public string? PhaseGroundComments { get; set; }

    public SignOff Tester { get; set; } = new();
    public SignOff Foreman { get; set; } = new();
    public SignOff QaQcManager { get; set; } = new();
    public SignOff Superintendent { get; set; } = new();
}
