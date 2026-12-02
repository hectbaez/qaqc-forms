using System.Net;
using Microsoft.AspNetCore.Html;

namespace QaqcForms.Pages;

/// <summary>Pequeños helpers para generar inputs con nombres de binding.</summary>
public static class FormUi
{
    static string E(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static IHtmlContent In(string name, string? value, string type = "text", string cls = "form-control form-control-sm")
        => new HtmlString($"<input type=\"{type}\" name=\"{E(name)}\" value=\"{E(value)}\" class=\"{cls}\" />");

    public static IHtmlContent Sel(string name, string? value, params (string v, string t)[] opts)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append($"<select name=\"{E(name)}\" class=\"form-select form-select-sm\"><option value=\"\"></option>");
        foreach (var (v, t) in opts)
            sb.Append($"<option value=\"{E(v)}\"{(v == value ? " selected" : "")}>{E(t)}</option>");
        sb.Append("</select>");
        return new HtmlString(sb.ToString());
    }

    public static IHtmlContent Check(string name, bool value, string label)
        => new HtmlString($"<div class=\"form-check\"><label class=\"form-check-label\"><input type=\"checkbox\" class=\"form-check-input\" name=\"{E(name)}\" value=\"true\"{(value ? " checked" : "")} /> {E(label)}</label></div>");

    public static IHtmlContent YesNoNa(string name, string? value)
    {
        var sb = new System.Text.StringBuilder("<div class=\"d-flex gap-3\">");
        foreach (var (v, t) in new[] { ("YES", "SÍ / YES"), ("NO", "NO"), ("NA", "N/A") })
            sb.Append($"<label><input type=\"radio\" class=\"form-check-input\" name=\"{E(name)}\" value=\"{v}\"{(v == value ? " checked" : "")} /> {t}</label>");
        sb.Append("</div>");
        return new HtmlString(sb.ToString());
    }

    public static readonly (string, string)[] ConductorSpecs =
    {
        ("1", "1 - Phase Conductor"), ("2", "2 - Ground Conductor"), ("3", "3 - Neutral Conductor"),
        ("4", "4 - Ground Jumper"), ("5", "5 - Bldg Ground")
    };
    public static readonly (string, string)[] TorqueSources =
    {
        ("1", "1 - Equipment Label"), ("2", "2 - Breaker Label"), ("3", "3 - Equipment Submittal"),
        ("4", "4 - O&Ms"), ("5", "5 - UL486A-B"), ("6", "6 - NETA 100.12")
    };
    public static readonly (string, string)[] Connections = { ("1", "1 - Compression Lug"), ("2", "2 - Mech Lug") };
    public static readonly (string, string)[] YesNo = { ("Yes", "Yes"), ("No", "No") };
    public static readonly (string, string)[] MeggerUnits = { ("MΩ", "MΩ"), ("GΩ", "GΩ"), ("kΩ", "kΩ") };
}
