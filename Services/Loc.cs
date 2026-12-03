using Microsoft.JSInterop;
using QaqcForms.Data;

namespace QaqcForms.Services;

/// <summary>Idioma de la interfaz (English / Español). Se recuerda en localStorage.</summary>
public class Loc
{
    const string Key = "qaqc.lang";
    readonly IJSRuntime _js;
    bool _init;

    public string Lang { get; private set; } = "en";
    public event Action? Changed;

    public Loc(IJSRuntime js) => _js = js;

    /// <summary>Lee el idioma guardado; si no hay, usa el del navegador (español si empieza por "es", si no inglés).</summary>
    public async Task InitAsync()
    {
        if (_init) return;
        _init = true;
        var saved = await _js.InvokeAsync<string?>("localStorage.getItem", Key);
        if (saved is "en" or "es") { Lang = saved; return; }
        var nav = await _js.InvokeAsync<string?>("eval", "navigator.language || 'en'");
        Lang = nav != null && nav.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? "es" : "en";
    }

    public async Task SetAsync(string lang)
    {
        if (lang == Lang) return;
        Lang = lang;
        await _js.InvokeVoidAsync("localStorage.setItem", Key, lang);
        await _js.InvokeVoidAsync("eval", $"document.documentElement.lang='{lang}'");
        Changed?.Invoke();
    }

    public string this[string key] =>
        T.TryGetValue(key, out var v) ? (Lang == "es" ? v.es : v.en) : key;

    public string this[string key, params object[] args] => string.Format(this[key], args);

    public string FormName(FormKind k) => this["form." + k];

    public string Role(bool admin) => this[admin ? "role.admin" : "role.user"];

    static readonly Dictionary<string, (string en, string es)> T = new()
    {
        // Forms
        ["form.Torque"] = ("Torque Report", "Reporte de Torque"),
        ["form.Megger"] = ("Insulation Resistance Test (Megger)", "Prueba de Resistencia de Aislamiento (Megger)"),
        ["form.Ptp"] = ("Continuity Verification (Point to Point)", "Verificación de Continuidad (Point to Point)"),
        ["role.admin"] = ("Administrator", "Administrador"),
        ["role.user"] = ("User", "Usuario"),

        // Layout
        ["menu"] = ("Menu", "Menú"),
        ["nav.forms"] = ("My forms", "Mis formularios"),
        ["nav.admin"] = ("Administration", "Administración"),
        ["nav.users"] = ("Users & permissions", "Usuarios y permisos"),
        ["nav.data"] = ("Test data", "Datos de prueba"),
        ["signout"] = ("Sign out", "Salir"),
        ["badge"] = ("TEST MODE · data stored in this browser", "MODO PRUEBAS · datos en este navegador"),
        ["language"] = ("Language", "Idioma"),
        ["loading"] = ("Loading…", "Cargando…"),

        // Login
        ["login.welcome"] = ("Welcome", "Bienvenido"),
        ["login.subtitle"] = ("Sign in to fill out your QA/QC forms", "Ingresa para llenar tus formularios QA/QC"),
        ["login.user"] = ("Username", "Usuario"),
        ["login.password"] = ("Password", "Contraseña"),
        ["login.enter"] = ("Sign in", "Entrar"),
        ["login.error"] = ("Incorrect username or password.", "Usuario o contraseña incorrectos."),
        ["login.hint"] = ("<strong>Test mode.</strong> Fictional data stored only in your browser.<br />Try <code>admin</code> / <code>Admin-Demo-2026!</code> or <code>tecnico1</code> / <code>Demo-1234!</code>.",
                          "<strong>Modo pruebas.</strong> Datos ficticios guardados solo en tu navegador.<br />Prueba con <code>admin</code> / <code>Admin-Demo-2026!</code> o <code>tecnico1</code> / <code>Demo-1234!</code>."),

        // Home
        ["home.title"] = ("My forms", "Mis formularios"),
        ["home.sub"] = ("Create a new form or continue an existing one.", "Crea un formulario nuevo o continúa uno existente."),
        ["home.noforms"] = ("You have no forms assigned. Ask the administrator to grant you permissions.", "No tienes formularios asignados. Pide al administrador que te asigne permisos."),
        ["home.new"] = ("+ New", "+ Nuevo"),
        ["home.all"] = ("All forms", "Todos los formularios"),
        ["home.mine"] = ("Completed forms", "Formularios llenados"),
        ["th.form"] = ("Form", "Formulario"),
        ["th.equipment"] = ("Equipment", "Equipo"),
        ["th.date"] = ("Date", "Fecha"),
        ["th.status"] = ("Status", "Estado"),
        ["th.coords"] = ("Coordinates", "Coordenadas"),
        ["th.by"] = ("Filled by", "Llenado por"),
        ["status.submitted"] = ("Submitted", "Enviado"),
        ["status.draft"] = ("Draft", "Borrador"),
        ["view"] = ("View", "Ver"),
        ["continue"] = ("Continue", "Continuar"),
        ["home.empty"] = ("There are no forms yet.", "Aún no hay formularios."),

        // Users
        ["users.title"] = ("Users & permissions", "Usuarios y permisos"),
        ["users.sub"] = ("Define who can fill out each form.", "Define quién puede llenar cada formulario."),
        ["users.new"] = ("+ New user", "+ Nuevo usuario"),
        ["th.user"] = ("Username", "Usuario"),
        ["th.name"] = ("Name", "Nombre"),
        ["th.role"] = ("Role", "Rol"),
        ["th.allowed"] = ("Allowed forms", "Formularios permitidos"),
        ["active"] = ("Active", "Activo"),
        ["inactive"] = ("Inactive", "Inactivo"),
        ["all"] = ("All", "Todos"),
        ["edit"] = ("Edit", "Editar"),
        ["noperm"] = ("You do not have permission to view this page.", "No tienes permiso para ver esta página."),
        ["useredit.new"] = ("New user", "Nuevo usuario"),
        ["useredit.edit"] = ("Edit user", "Editar usuario"),
        ["useredit.fullname"] = ("Full name", "Nombre completo"),
        ["useredit.password"] = ("Password (test only, stored as plain text)", "Contraseña (solo pruebas, se guarda en texto plano)"),
        ["useredit.admin"] = ("Administrator (manages users, sees and fills all forms)", "Administrador (gestiona usuarios, ve y llena todos los formularios)"),
        ["useredit.forms"] = ("Forms this user can fill out", "Formularios que puede llenar"),
        ["save"] = ("Save", "Guardar"),
        ["cancel"] = ("Cancel", "Cancelar"),
        ["err.required"] = ("Username and name are required.", "Usuario y nombre son obligatorios."),
        ["err.pwd"] = ("The password is required.", "La contraseña es obligatoria."),
        ["err.dup"] = ("That username already exists.", "Ese nombre de usuario ya existe."),
        ["err.self"] = ("You cannot remove your own administrator role or deactivate yourself.", "No puedes quitarte el rol de administrador ni desactivarte a ti mismo."),

        // Data admin
        ["data.title"] = ("Test data", "Datos de prueba"),
        ["data.sub"] = ("This is a static site: initial data comes from <code>wwwroot/data/*.json</code> and your changes are stored only in this browser.",
                        "Este sitio es estático: los datos iniciales salen de <code>wwwroot/data/*.json</code> y tus cambios se guardan solo en este navegador."),
        ["data.reset.title"] = ("Reset", "Restablecer"),
        ["data.reset.text"] = ("Discards the changes made in this browser and reloads the original JSON files.", "Borra los cambios hechos en este navegador y vuelve a cargar los JSON originales."),
        ["data.reset.btn"] = ("Reset to original data", "Restablecer datos originales"),
        ["data.reset.done"] = ("Data has been reset.", "Datos restablecidos."),
        ["data.export.title"] = ("Export", "Exportar"),
        ["data.export.text"] = ("Download the current state as JSON (for example to replace the files in the repository).", "Descarga el estado actual como JSON (por ejemplo para reemplazar los archivos del repositorio)."),
        ["data.export.users"] = ("Download users.json", "Descargar users.json"),
        ["data.export.subs"] = ("Download submissions.json", "Descargar submissions.json"),

        // Form page
        ["form.denied"] = ("You do not have permission for this form.", "No tienes permiso para este formulario."),
        ["form.back"] = ("Back to start", "Volver al inicio"),
        ["form.document"] = ("Document", "Documento"),
        ["form.filledby"] = (" · Filled by {0}", " · Llenado por {0}"),
        ["form.saved"] = ("Draft saved.", "Borrador guardado."),
        ["form.backbtn"] = ("← Back", "← Volver"),
        ["form.savedraft"] = ("Save draft", "Guardar borrador"),
        ["form.submit"] = ("Submit form", "Enviar formulario"),
        ["form.reopen"] = ("Reopen for editing (admin)", "Reabrir para edición (admin)"),
        ["form.err.coords"] = ("Could not capture the coordinates. ", "No se pudieron capturar las coordenadas. "),
        ["form.err.coords2"] = ("Enable device location, wait a few seconds and try again.", "Activa la ubicación del dispositivo, espera unos segundos y vuelve a intentar."),
        ["form.err.equipment"] = ("The equipment (Equipment ID / Equip. Name) is required to submit.", "El equipo (Equipment ID / Equip. Name) es obligatorio para enviar."),
        ["geo.denied"] = ("Location permission denied. Enable it in your browser.", "Permiso de ubicación denegado. Actívalo en el navegador."),
        ["geo.unavailable"] = ("Location unavailable.", "Ubicación no disponible."),
        ["geo.unsupported"] = ("This browser does not support geolocation.", "Este navegador no soporta geolocalización."),
        ["addrow"] = ("+ Add row", "+ Agregar fila"),
        ["export.excel"] = ("Export Excel", "Exportar Excel"),
        ["export.error"] = ("Could not generate the Excel file: {0}", "No se pudo generar el Excel: {0}"),

        // Torque
        ["t.hint.wiresets"] = ("Sets per physical install", "Sets por instalación física"),
        ["t.hint.wiresize"] = ("No. of phases and wire size", "Nº de fases y calibre"),
        ["t.hint.itemtorque"] = ("Breaker name per drawing", "Nombre del breaker según plano"),
        ["t.hint.bolt"] = ("Hex head bolts only", "Solo tornillos hex"),
        ["t.hint.setscrew"] = ("Slotted / Allen head", "Slotted / Allen"),
        ["t.hint.qty"] = ("Total bolts / set screws", "Total tornillos"),
        ["t.hint.torque"] = ("In/Lbs - Ft/Lbs", "In/Lbs - Ft/Lbs"),
        ["t.signoff.q"] = ("Installer/Witness Sign Off: Has the torque value, torque paint and material been installed and verified per spec./NEC code?",
                           "Installer/Witness Sign Off: ¿Se instalaron y verificaron el valor de torque, la pintura de torque y el material según especificación/NEC?"),
        ["signoff"] = ("VERIFICATION SIGN OFF", "VERIFICATION SIGN OFF"),

        // Megger
        ["m.note"] = ("NOTE: verify all test points before operating the megohmmeter. DO NOT test on energized circuits or electronic power devices! Failure to follow this can result in equipment damage, shock, burns or death.",
                      "NOTA: verifique todos los puntos de prueba antes de operar el megóhmetro. NO pruebe en circuitos energizados ni en dispositivos electrónicos de potencia. No seguir esto puede causar daños al equipo, descargas, quemaduras o la muerte."),

        // PTP
        ["p.prelim"] = ("PRELIMINARY STEPS — mark YES, NO or N/A", "PRELIMINARY STEPS — marcar YES, NO o N/A"),
        ["p.answer"] = ("Answer", "Respuesta"),
        ["p.verif"] = ("POINT TO POINT VERIFICATION — check once continuity has been confirmed", "POINT TO POINT VERIFICATION — marcar cuando la continuidad esté confirmada"),
        ["p.confirmed"] = ("Continuity confirmed", "Continuidad confirmada"),
        ["p.verified"] = ("POINT TO POINT VERIFIED — SIGN OFF", "POINT TO POINT VERIFIED — SIGN OFF"),
        ["yes"] = ("YES", "SÍ"),
        ["no"] = ("NO", "NO"),
        ["na"] = ("N/A", "N/A"),
    };
}
