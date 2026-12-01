using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.Documents;

/// <summary>
/// Settings der Office-Dokumente-Reader (Word/Excel/PowerPoint)
/// (Spec 0020 §Plugin-Settings).
/// </summary>
public sealed class DocumentsConfig
{
    /// <summary>Maximale Laenge des per UIA extrahierten Textes (KB).</summary>
    [Description("Maximale Laenge des per UIA extrahierten Textes (Word/Excel/PowerPoint).")]
    [JsonPropertyName("maxTextKB")]
    public int MaxTextKB { get; set; } = 64;

    /// <summary>UIA-basierte Text-Extraktion aktivieren. Fallback: Title-only.</summary>
    [Description("UIA-basierte Text-Extraktion. false = nur Titel-Capture (Fallback).")]
    [JsonPropertyName("enableUiaExtraction")]
    public bool EnableUiaExtraction { get; set; } = true;
}
