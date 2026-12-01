using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.Pdf;

/// <summary>
/// Konfiguration fuer den PDF-Viewer-Reader (Spec 0004 Erweiterung, Martin 2026-07-04).
/// Iter. 1: nur Title-Parsing + Process-Erkennung. Voller PDF-Inhalt via PdfPig in Iter. 2.
/// </summary>
public sealed class PdfConfig
{
    /// <summary>
    /// Liste der PDF-Viewer-Prozesse (case-insensitive). Default enthaelt Adobe Reader,
    /// Acrobat, SumatraPDF, Foxit Reader, PDF-XChange, Edge und Chrome.
    /// </summary>
    [Description("PDF-Viewer-Prozesse (case-insensitive substring). Default: Adobe Reader, Acrobat, SumatraPDF, Foxit, PDF-XChange, Edge, Chrome.")]
    [JsonPropertyName("processes")]
    public List<string> Processes { get; set; } = new()
    {
        "AcroRd32",
        "Acrobat",
        "SumatraPDF",
        "FoxitReader",
        "PDFXEdit",
        "msedge",
        "chrome"
    };
}
