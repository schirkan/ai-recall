using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.OneNote;

/// <summary>
/// OneNote-Plugin-Settings (Spec 0020 §Plugin-Settings).
/// <para>
/// Pattern: analog Outlook (Spec 0004 Iter. 3) — Read-only, kein Background-Poll.
/// OneNote ist Page-orientiert (kein Daten-Stream wie Outlook-Mails).
/// </para>
/// </summary>
public sealed class OneNoteConfig
{
    /// <summary>Master-Switch. <c>false</c> liefert der Reader immer <c>null</c>.</summary>
    [Description("Master-Switch. false = OneNote-Reader deaktiviert.")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Maximale Laenge des Page-Contents im Markdown (KB). Laenger = abgeschnitten
    /// mit Hinweis-Block am Ende.
    /// </summary>
    [Description("Maximale Laenge der OneNote-Page-Contents im Markdown (KB). Laenger = abgeschnitten mit Hinweis-Block.")]
    [JsonPropertyName("maxContentKB")]
    public int MaxContentKB { get; set; } = 256;

    /// <summary><c>one:Image</c>-Embeds in Markdown konvertieren. Default <c>false</c> —
    /// Base64-Inflation in MD-Files und Datenschutz-Risiko bei handschriftlichen
    /// Skizzen. Aktivieren nur wenn explizit gewuenscht.</summary>
    [Description("one:Image-Embeds in Markdown konvertieren. Default false (Base64-Inflation + Datenschutz).")]
    [JsonPropertyName("includeImages")]
    public bool IncludeImages { get; set; } = false;

    /// <summary><c>one:Tag</c> (To-Do-Marker, <c>#tag-name</c>) in Markdown konvertieren.</summary>
    [Description("one:Tag (To-Do-Marker, #tag-name) in Markdown konvertieren.")]
    [JsonPropertyName("includeTags")]
    public bool IncludeTags { get; set; } = true;

    /// <summary>
    /// Hierarchy-Tiefe im Frontmatter:
    /// <see cref="OneNoteHierarchyDepth.PageOnly"/>,
    /// <see cref="OneNoteHierarchyDepth.PageAndSection"/> (Default),
    /// <see cref="OneNoteHierarchyDepth.PageAndSectionAndNotebook"/>.
    /// </summary>
    [Description("Hierarchy-Tiefe im Frontmatter: PageOnly / PageAndSection (Default) / PageAndSectionAndNotebook.")]
    [JsonPropertyName("hierarchyDepth")]
    public OneNoteHierarchyDepth HierarchyDepth { get; set; } = OneNoteHierarchyDepth.PageAndSection;

    /// <summary>
    /// Active-Page-Strategie (Spec 0010 Section "Active-Page-Strategie"):
    /// <see cref="OneNoteActivePageStrategy.WindowsApi"/> (Default, schnellste via
    /// <c>Windows.CurrentWindow.CurrentPageId</c>),
    /// <see cref="OneNoteActivePageStrategy.HierarchyXml"/> (Fallback via
    /// <c>isCurrentlyViewed="true"</c>),
    /// <see cref="OneNoteActivePageStrategy.Auto"/> (alle 4 Stages probieren bis Erfolg).
    /// </summary>
    [Description("Active-Page-Strategie: WindowsApi (schnellste) / HierarchyXml (Fallback) / Auto (alle Stages).")]
    [JsonPropertyName("activePageStrategy")]
    public OneNoteActivePageStrategy ActivePageStrategy { get; set; } = OneNoteActivePageStrategy.WindowsApi;

    /// <summary>
    /// OnPoll-Intervall in Sekunden. <c>0</c> (Default) = Read-only, kein
    /// Background-Poll. OneNote ist Page-orientiert, OnPoll ist i. d. R. nicht
    /// sinnvoll — Capture wird ueber den Trigger (Foreground-Event) ausgeloest.
    /// </summary>
    [Description("OnPoll-Intervall in Sekunden. 0 (Default) = Read-only, kein Background-Poll.")]
    [JsonPropertyName("pollIntervalSeconds")]
    public int PollIntervalSeconds { get; set; } = 0;

    /// <summary>
    /// Notebook-Namen-Patterns (case-insensitive substring), die ignoriert werden,
    /// z. B. <c>"*.deleted"</c>, <c>"Archive 2024"</c>.
    /// </summary>
    [Description("Notebook-Namen-Patterns (case-insensitive substring), z.B. '*.deleted', 'Archive 2024'.")]
    [JsonPropertyName("skipNotebookPatterns")]
    public List<string> SkipNotebookPatterns { get; set; } = new();
}

/// <summary>Hierarchy-Tiefe im OneNote-Frontmatter (Spec 0010).</summary>
public enum OneNoteHierarchyDepth
{
    /// <summary>Nur die Page.</summary>
    PageOnly,

    /// <summary>Page + Section (Default).</summary>
    PageAndSection,

    /// <summary>Page + Section + Notebook.</summary>
    PageAndSectionAndNotebook
}

/// <summary>Strategie zur Ermittlung der aktiven OneNote-Page (Spec 0010).</summary>
public enum OneNoteActivePageStrategy
{
    /// <summary>Schnellste Variante via <c>Windows.CurrentWindow.CurrentPageId</c> (Default).</summary>
    WindowsApi,

    /// <summary>Fallback via <c>isCurrentlyViewed="true"</c> im Hierarchy-XML.</summary>
    HierarchyXml,

    /// <summary>Alle Stages der Reihe nach probieren, bis eine succeeds.</summary>
    Auto
}
