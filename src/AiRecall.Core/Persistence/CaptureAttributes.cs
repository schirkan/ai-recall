using System.Collections.Generic;
using System.Linq;

namespace AiRecall.Core.Persistence;

/// <summary>
/// Zentrale Attribut-Politik fuer alle Capture-Markdown-Dateien.
/// </summary>
/// <remarks>
/// <para>
/// In Dateien geschrieben werden ausschliesslich Felder, die als Identifier
/// dienen (url, pfad, id) oder fuer die spaetere menschliche Durchsicht
/// sinnvoll sind (Titel, Absender, Ordner, Zeitstempel, unread, ...).
/// </para>
/// <para>
/// Rein technische Felder (source, strategy, hasContent, includeTags, ...)
/// bleiben im Reader-Ergebnis, werden aber nicht persistiert. Transport-Felder
/// fuer die Pipeline (uiaContent) sind ebenfalls nicht Teil des Frontmatters.
/// </para>
/// </remarks>
public static class CaptureAttributes
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        // Identifier
        "url", "path", "filePath", "fileName", "entryId", "pageId", "chatId",
        // Review-relevante Felder
        "tabTitle", "subject", "from", "folder", "receivedTime", "unread", "direction",
        "pageTitle", "notebook", "section", "lastModified", "attachments",
        "chatTitle", "chatType", "isMeeting", "senders", "pageInfo", "isUntitled",
    };

    /// <summary>Ist der Attribut-Name fuer das Frontmatter erlaubt?</summary>
    public static bool IsAllowed(string key) => Allowed.Contains(key);

    /// <summary>
    /// Filtert Attribute auf die erlaubte Menge. Reihenfolge bleibt erhalten.
    /// Leere Werte werden verworfen — sie wuerden das Frontmatter nur mit
    /// Leerwerten fuellen.
    /// </summary>
    public static IEnumerable<KeyValuePair<string, string>> Filter(
        IEnumerable<KeyValuePair<string, string>>? attributes)
    {
        if (attributes is null) return Enumerable.Empty<KeyValuePair<string, string>>();
        return attributes.Where(a => IsAllowed(a.Key) && !string.IsNullOrWhiteSpace(a.Value));
    }
}
