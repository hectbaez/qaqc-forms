using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.JSInterop;
using QaqcForms.Data;

namespace QaqcForms.Services;

public record ExportResult(byte[] Bytes, string FileName, string? Warning);

/// <summary>
/// Exporta un formulario a .xlsx usando como base la plantilla Excel original (wwwroot/templates/*.xlsx).
/// Solo se rellenan los valores de las celdas; estilos, bordes, anchos, logo e impresión quedan idénticos.
/// </summary>
public class ExcelExporter
{
    public const string MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    const int TorqueRowsPerPage = 17, TorquePages = 2, MeggerMaxRows = 15;

    static readonly XNamespace M = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    readonly HttpClient _http;
    readonly Microsoft.JSInterop.IJSRuntime _js;
    readonly Dictionary<FormKind, byte[]> _templates = new();

    public ExcelExporter(HttpClient http, Microsoft.JSInterop.IJSRuntime js) { _http = http; _js = js; }

    /// <summary>Genera el Excel y lo descarga en el navegador. Devuelve un aviso (o null).</summary>
    public async Task<string?> DownloadAsync(FormSubmission s)
    {
        var r = await ExportAsync(s);
        await _js.InvokeVoidAsync("qaqcDownloadBytes", r.FileName, r.Bytes, MimeType);
        return r.Warning;
    }

    public async Task<ExportResult> ExportAsync(FormSubmission s)
    {
        var kind = s.Kind;
        if (!_templates.TryGetValue(kind, out var tpl))
        {
            var file = kind switch { FormKind.Torque => "torque", FormKind.Megger => "megger", _ => "ptp" };
            tpl = await _http.GetByteArrayAsync($"templates/{file}.xlsx");
            _templates[kind] = tpl;
        }

        using var ms = new MemoryStream();
        ms.Write(tpl, 0, tpl.Length);
        string? warning;
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, leaveOpen: true))
        {
            var pkg = new Package(zip);
            warning = kind switch
            {
                FormKind.Torque => FillTorque(pkg, s),
                FormKind.Megger => FillMegger(pkg, s),
                _ => FillPtp(pkg, s)
            };
        }
        return new ExportResult(ms.ToArray(), FileName(s), warning);
    }

    static string FileName(FormSubmission s)
    {
        var eq = Regex.Replace(string.IsNullOrWhiteSpace(s.EquipmentId) ? "form" : s.EquipmentId.Trim(), @"[^\w\-\.]+", "_");
        return s.Kind switch
        {
            FormKind.Torque => $"TORQUE_{eq}.xlsx",
            FormKind.Megger => $"{eq}_Megger.xlsx",
            _ => $"PTP_{eq}.xlsx"
        };
    }

    // ===================== Torque (Form-QAQC-04) =====================
    string? FillTorque(Package pkg, FormSubmission s)
    {
        var d = s.ReadData<TorqueData>();
        var rows = d.Rows.Where(r => !IsEmpty(r)).ToList();
        string? warning = null;
        var max = TorqueRowsPerPage * TorquePages;
        if (rows.Count > max)
        {
            warning = $"Torque: the Excel template holds {max} rows; {rows.Count - max} row(s) were left out.";
            rows = rows.Take(max).ToList();
        }
        var pages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)TorqueRowsPerPage));

        for (int p = 0; p < pages; p++)
        {
            var sh = pkg.Sheet($"xl/worksheets/sheet{p + 1}.xml");
            sh.Set("E4", s.ProjectName); sh.Set("E5", d.Location); sh.Set("E6", s.ProjectNumber);
            sh.Set("E7", s.EquipmentId); sh.Set("E8", Date(s.FormDate));
            sh.Set("M4", d.ToolManufacturer); sh.Set("M5", d.ToolModel); sh.Set("M6", d.ToolSerial); sh.Set("M7", Date(d.ToolCalDate));

            var slice = rows.Skip(p * TorqueRowsPerPage).Take(TorqueRowsPerPage).ToList();
            for (int i = 0; i < slice.Count; i++)
            {
                var r = slice[i]; var n = 12 + i;
                sh.Set($"A{n}", r.ConductorSpec); sh.Set($"B{n}", r.TorqueSource);
                sh.Set($"C{n}", r.WireSets); sh.Set($"D{n}", r.WireSize); sh.Set($"E{n}", r.ItemTorque);
                sh.Set($"H{n}", r.BoltSize); sh.Set($"J{n}", r.SetScrewSize); sh.Set($"L{n}", r.ConnectionType);
                sh.Set($"N{n}", r.Quantity); sh.Set($"O{n}", r.TorqueValue);
                sh.Set($"P{n}", r.TorquePainted?.ToUpperInvariant());
            }

            if (p == pages - 1) // comentarios y firmas en la última página usada
            {
                sh.Set("A30", d.Comments);
                sh.Set("A36", d.Installer.Name); sh.Set("E36", Date(d.Installer.Date));
                sh.Set("G36", d.Foreman.Name); sh.Set("O36", Date(d.Foreman.Date));
                sh.Set("A38", d.QaQcTech.Name); sh.Set("E38", Date(d.QaQcTech.Date));
                sh.Set("G38", d.Superintendent.Name); sh.Set("O38", Date(d.Superintendent.Date));
            }
            sh.Save();
        }

        if (pages == 1) RemoveTorquePage2(pkg);
        return warning;
    }

    /// <summary>Si todo cabe en una página, se quita la hoja "Page 2" vacía del libro.</summary>
    static void RemoveTorquePage2(Package pkg)
    {
        var wb = pkg.ReadText("xl/workbook.xml");
        wb = Regex.Replace(wb, @"<sheet [^>]*name=""Page 2""[^>]*/>", "");
        wb = Regex.Replace(wb, @"<definedName [^>]*localSheetId=""1""[^>]*>.*?</definedName>", "", RegexOptions.Singleline);
        wb = wb.Replace("activeTab=\"1\"", "activeTab=\"0\"");
        pkg.WriteText("xl/workbook.xml", wb);

        var rels = pkg.ReadText("xl/_rels/workbook.xml.rels");
        rels = Regex.Replace(rels, @"<Relationship [^>]*Target=""worksheets/sheet2\.xml""[^>]*/>", "");
        pkg.WriteText("xl/_rels/workbook.xml.rels", rels);

        var ct = pkg.ReadText("[Content_Types].xml");
        ct = Regex.Replace(ct, @"<Override PartName=""/xl/worksheets/sheet2\.xml""[^>]*/>", "");
        ct = Regex.Replace(ct, @"<Override PartName=""/xl/drawings/drawing2\.xml""[^>]*/>", "");
        pkg.WriteText("[Content_Types].xml", ct);

        foreach (var part in new[] { "xl/worksheets/sheet2.xml", "xl/worksheets/_rels/sheet2.xml.rels",
                                     "xl/drawings/drawing2.xml", "xl/drawings/_rels/drawing2.xml.rels",
                                     "xl/printerSettings/printerSettings2.bin" })
            pkg.Delete(part);

        // app.xml lista las hojas; se deja coherente
        if (pkg.Exists("docProps/app.xml"))
        {
            var app = pkg.ReadText("docProps/app.xml");
            app = Regex.Replace(app, @"<vt:lpstr>Page 2</vt:lpstr>", "");
            app = Regex.Replace(app, @"<vt:lpstr>'Page 2'!Print_Area</vt:lpstr>", "");
            app = Regex.Replace(app, @"(<vt:lpstr>Worksheets</vt:lpstr></vt:variant><vt:variant><vt:i4>)2(</vt:i4>)", "${1}1${2}");
            app = Regex.Replace(app, @"(<vt:lpstr>Named Ranges</vt:lpstr></vt:variant><vt:variant><vt:i4>)2(</vt:i4>)", "${1}1${2}");
            app = Regex.Replace(app, @"(<TitlesOfParts><vt:vector size="")4("")", "${1}2${2}");
            pkg.WriteText("docProps/app.xml", app);
        }
    }

    // ===================== Megger (Form-QAQC-03) =====================
    string? FillMegger(Package pkg, FormSubmission s)
    {
        var d = s.ReadData<MeggerData>();
        var rows = d.Rows.Where(r => !IsEmpty(r)).ToList();
        string? warning = null;
        if (rows.Count > MeggerMaxRows)
        {
            warning = $"Megger: the Excel template holds {MeggerMaxRows} rows; {rows.Count - MeggerMaxRows} row(s) were left out.";
            rows = rows.Take(MeggerMaxRows).ToList();
        }

        var sh = pkg.Sheet("xl/worksheets/sheet1.xml");
        sh.Set("C2", s.ProjectName); sh.Set("C3", s.ProjectNumber); sh.Set("C4", Date(s.FormDate)); sh.Set("C5", d.InsulationTester);
        sh.Set("H2", d.TesterManufacturer); sh.Set("H3", d.TesterModel); sh.Set("H4", d.TesterSerial); sh.Set("H5", Date(d.TesterCalDate));

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i]; var n = 8 + i;
            sh.Set($"A{n}", r.FeederTag); sh.Set($"B{n}", r.CableSize); sh.Set($"C{n}", r.FromEquipment); sh.Set($"D{n}", r.ToEquipment);
            sh.Set($"E{n}", r.PgA); sh.Set($"F{n}", r.PgB); sh.Set($"G{n}", r.PgC);
            sh.Set($"H{n}", r.PpAB); sh.Set($"I{n}", r.PpBC); sh.Set($"J{n}", r.PpCA);
            sh.Set($"K{n}", r.PnNA); sh.Set($"L{n}", r.PnNB); sh.Set($"M{n}", r.PnNC); sh.Set($"N{n}", r.PnNG);
            sh.Set($"O{n}", r.Units);
        }

        sh.Set("A27", d.Tester.Name); sh.Set("D27", Date(d.Tester.Date));
        sh.Set("F27", d.Foreman.Name); sh.Set("L27", Date(d.Foreman.Date));
        sh.Set("A29", d.QaQcManager.Name); sh.Set("D29", Date(d.QaQcManager.Date));
        sh.Set("F29", d.Superintendent.Name); sh.Set("L29", Date(d.Superintendent.Date));
        sh.Save();
        return warning;
    }

    // ===================== Point to Point (Form-QAQC-02) =====================
    string? FillPtp(Package pkg, FormSubmission s)
    {
        var d = s.ReadData<PtpData>();
        var sh = pkg.Sheet("xl/worksheets/sheet1.xml");
        sh.Set("C2", s.ProjectName); sh.Set("C3", s.ProjectNumber); sh.Set("C4", s.EquipmentId); sh.Set("C5", d.FedFrom);
        sh.Set("H2", Date(s.FormDate)); sh.Set("H3", d.TesterInfo); sh.Set("H4", Date(d.TesterCalDate)); sh.Set("H5", d.EmerFedFrom);

        // Checklist preliminar: tres casillas YES / NO / N/A por fila
        sh.SetBool("D9", d.LockoutReview == "YES"); sh.SetBool("E9", d.LockoutReview == "NO"); sh.SetBool("F9", d.LockoutReview == "NA");
        sh.Set("G9", d.LockoutComments);
        sh.SetBool("D10", d.MatchesOneLine == "YES"); sh.SetBool("E10", d.MatchesOneLine == "NO"); sh.SetBool("F10", d.MatchesOneLine == "NA");
        sh.Set("G10", d.MatchesOneLineComments);

        // Continuidad punto a punto
        sh.SetBool("D14", d.PhasePhaseAB); sh.SetBool("E14", d.PhasePhaseBC); sh.SetBool("F14", d.PhasePhaseCA); sh.Set("G13", d.PhasePhaseComments);
        sh.SetBool("D16", d.PhaseNeutralAN); sh.SetBool("E16", d.PhaseNeutralBN); sh.SetBool("F16", d.PhaseNeutralCN); sh.Set("G15", d.PhaseNeutralComments);
        sh.SetBool("D18", d.PhaseGroundAG); sh.SetBool("E18", d.PhaseGroundBG); sh.SetBool("F18", d.PhaseGroundCG); sh.Set("G17", d.PhaseGroundComments);

        sh.Set("A21", d.Tester.Name); sh.Set("D21", Date(d.Tester.Date)); sh.Set("F21", d.Foreman.Name); sh.Set("I21", Date(d.Foreman.Date));
        sh.Set("A23", d.QaQcManager.Name); sh.Set("D23", Date(d.QaQcManager.Date)); sh.Set("F23", d.Superintendent.Name); sh.Set("I23", Date(d.Superintendent.Date));
        sh.Save();
        return null;
    }

    // ===================== utilidades =====================
    static string? Date(string? iso) =>
        DateTime.TryParse(iso, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)
            ? d.ToString("MM/dd/yyyy") : iso;

    static string? Date(DateOnly? d) => d?.ToString("MM/dd/yyyy");

    static bool IsEmpty(object row) =>
        row.GetType().GetProperties().All(p => string.IsNullOrWhiteSpace(p.GetValue(row) as string));

    /// <summary>Acceso a las partes del .xlsx (zip).</summary>
    sealed class Package
    {
        readonly ZipArchive _zip;
        public Package(ZipArchive zip) => _zip = zip;

        public bool Exists(string name) => _zip.GetEntry(name) != null;

        public string ReadText(string name)
        {
            var e = _zip.GetEntry(name) ?? throw new InvalidOperationException($"Falta '{name}' en la plantilla.");
            using var sr = new StreamReader(e.Open(), new UTF8Encoding(false));
            return sr.ReadToEnd();
        }

        public void WriteText(string name, string text)
        {
            _zip.GetEntry(name)?.Delete();
            var e = _zip.CreateEntry(name, CompressionLevel.Optimal);
            using var s = e.Open();
            var b = new UTF8Encoding(false).GetBytes(text);
            s.Write(b, 0, b.Length);
        }

        public void Delete(string name) => _zip.GetEntry(name)?.Delete();

        public SheetEditor Sheet(string name) => new(this, name);
    }

    /// <summary>Edita los valores de las celdas de una hoja sin tocar sus estilos.</summary>
    sealed class SheetEditor
    {
        readonly Package _pkg;
        readonly string _name;
        readonly XDocument _doc;
        readonly XElement _data;

        public SheetEditor(Package pkg, string name)
        {
            _pkg = pkg; _name = name;
            _doc = XDocument.Parse(pkg.ReadText(name), LoadOptions.PreserveWhitespace);
            _data = _doc.Root!.Element(M + "sheetData")!;
        }

        public void Set(string cellRef, string? value)
        {
            if (string.IsNullOrEmpty(value)) return; // se deja la celda tal cual (vacía)
            var c = Cell(cellRef);
            c.RemoveNodes();
            c.SetAttributeValue("t", null);
            if (IsPlainNumber(value))
            {
                c.Add(new XElement(M + "v", value));
            }
            else
            {
                c.SetAttributeValue("t", "inlineStr");
                var t = new XElement(M + "t", value);
                t.SetAttributeValue(XNamespace.Xml + "space", "preserve");
                c.Add(new XElement(M + "is", t));
            }
        }

        public void SetBool(string cellRef, bool value)
        {
            var c = Cell(cellRef);
            c.RemoveNodes();
            c.SetAttributeValue("t", "b");
            c.Add(new XElement(M + "v", value ? "1" : "0"));
        }

        public void Save()
        {
            var sb = new StringBuilder();
            using (var xw = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true, Encoding = new UTF8Encoding(false) }))
                _doc.Root!.WriteTo(xw);
            _pkg.WriteText(_name, "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\r\n" + sb);
        }

        static bool IsPlainNumber(string v) =>
            Regex.IsMatch(v, @"^-?(0|[1-9]\d{0,14})(\.\d+)?$");

        XElement Cell(string cellRef)
        {
            var (col, row) = Split(cellRef);
            var rowEl = _data.Elements(M + "row").FirstOrDefault(r => (int?)r.Attribute("r") == row);
            if (rowEl == null)
            {
                rowEl = new XElement(M + "row", new XAttribute("r", row));
                var next = _data.Elements(M + "row").FirstOrDefault(r => (int)r.Attribute("r")! > row);
                if (next != null) next.AddBeforeSelf(rowEl); else _data.Add(rowEl);
            }
            var c = rowEl.Elements(M + "c").FirstOrDefault(x => (string?)x.Attribute("r") == cellRef);
            if (c == null)
            {
                c = new XElement(M + "c", new XAttribute("r", cellRef));
                var next = rowEl.Elements(M + "c").FirstOrDefault(x => Split((string)x.Attribute("r")!).col > col);
                if (next != null) next.AddBeforeSelf(c); else rowEl.Add(c);
            }
            return c;
        }

        static (int col, int row) Split(string r)
        {
            int i = 0, col = 0;
            while (i < r.Length && char.IsLetter(r[i])) col = col * 26 + (char.ToUpperInvariant(r[i++]) - 'A' + 1);
            return (col, int.Parse(r[i..]));
        }
    }
}
