using AiRecall.Core.Models;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Ergebnis eines App-Reader-Aufrufs. Wird in <c>*.content.md</c> unter dem
/// Capture-Verzeichnis persistiert (siehe Spec 0004 §"Persistenz").
/// </summary>
/// <param name="ContentMarkdown">Strukturierter Inhalt als Markdown. Bei
///   <see cref="IsThinReader"/>=<c>true</c> nur ein Platzhalter (z. B.
///   "_(siehe .content.md)_"), weil die echte Inhalts-Erzeugung
///   asynchron im <c>ConversionWorker</c> passiert.</param>
/// <param name="ContextLabel">Anzeige-Label (URL, Mail-Subject, Dokument-Pfad, …).</param>
/// <param name="ContextKind">Kategorie: "url", "mail", "document", "buffer", "path", …</param>
/// <param name="ReaderName">Anzeigename des Readers (z. B. "Browser (UIA)").</param>
/// <param name="ReaderVersion">Version der DLL (Assembly-Version).</param>
/// <param name="Extra">Zusaetzliche Attribute mit zwei Rollen:
///   <list type="bullet">
///     <item><b>Persistierte Attribute</b> — Identifier und Review-Infos, die
///       zentral in das YAML-Frontmatter geschrieben werden (z. B. <c>url</c>,
///       <c>entryId</c>, <c>from</c>, <c>subject</c>, <c>folder</c>, <c>unread</c>,
///       <c>pageId</c>, <c>chatId</c>). Zulaessig ist nur die Allowlist in
///       <c>AiRecall.Core.Persistence.CaptureAttributes</c>.</item>
///     <item><b>Transport-Felder</b> — <c>uiaContent</c> fuer die
///       Konvertierungs-Pipeline. Das Feld wird nach erfolgreicher Konvertierung
///       aus dem Frontmatter entfernt.</item>
///   </list>
///   Rein technische Felder (<c>source</c>, <c>strategy</c>,
///   <c>contentSource</c>, …) gehoeren nicht hierher, sondern in die interne
///   Reader-Logik. Details: Spec 0019.</param>
/// <param name="IsThinReader">Wenn <c>true</c>, liefert der Reader nur
///   strukturierte Metadaten (Title + FilePath + ggf. UIA) und ueberlaesst
///   die Inhalts-Aufbereitung dem async <c>ConversionWorker</c> (Spec 0007
///   Schritt 7). Default <c>false</c> → Reader erzeugt eigenen Content-Markdown
///   und <c>WriteContent</c> wird sofort aufgerufen.</param>
public sealed record AppReaderResult(
    string ContentMarkdown,
    string? ContextLabel,
    string? ContextKind,
    string ReaderName,
    string ReaderVersion,
    IReadOnlyDictionary<string, string>? Extra = null,
    bool IsThinReader = false
)
{
    public AppContentRecord ToContentRecord() =>
        new(ContentMarkdown, ContextLabel, ContextKind, ReaderName, ReaderVersion, Extra);

    /// <summary>Actual URL, without treating a browser's fallback tab title as a URL.</summary>
    public string? ContextUrl => Extra?.TryGetValue("url", out var url) == true
        ? url
        : string.Equals(ContextKind, "url", StringComparison.OrdinalIgnoreCase) &&
          Uri.TryCreate(ContextLabel, UriKind.Absolute, out _)
            ? ContextLabel
            : null;
}