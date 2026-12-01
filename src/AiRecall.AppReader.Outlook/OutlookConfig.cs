using System.ComponentModel;
using System.Text.Json.Serialization;

using AiRecall.Core.Configuration;

namespace AiRecall.AppReader.Outlook;

/// <summary>
/// Outlook-Plugin-Settings (Spec 0020 §Plugin-Settings).
/// <para>
/// Die Klasse liegt bewusst IM Plugin und nicht im Core: der Core kennt keine
/// plugin-spezifischen Settings-Klassen.
/// </para>
/// </summary>
public sealed class OutlookConfig
{
    /// <summary>Default-Filename für den EntryID-Dedup-State in <c>%APPDATA%/AiRecall/</c>.</summary>
    public const string DefaultSeenStateFileName = "outlook-seen.json";

    [Description("Outlook-Folder-Namen, die gescannt werden. Default: 'Inbox', 'Sent Items'.")]
    [JsonPropertyName("folders")]
    public List<string> Folders { get; set; } = new() { "Inbox", "Sent Items" };

    [Description("OnPoll-Intervall in Sekunden fuer Outlook-Folder-Scan. 0 = deaktiviert.")]
    [JsonPropertyName("pollIntervalSeconds")]
    public int PollIntervalSeconds { get; set; } = 60;

    /// <summary>Wenn true: Mails, die offenbar durch Outlook-Regeln "berührungslos" verarbeitet wurden, werden nicht persistiert.</summary>
    [Description("true: Mails ignorieren, die durch Outlook-Regeln automatisch verschoben wurden.")]
    [JsonPropertyName("ignoreAutoRuleMails")]
    public bool IgnoreAutoRuleMails { get; set; } = false;

    /// <summary>Maximale Anzahl Mails, die pro Sweep je Folder geprüft werden (Cap gegen riesige Postfächer).</summary>
    [Description("Maximale Anzahl Mails, die pro Sweep je Folder geprueft werden (Cap gegen riesige Postfaecher).")]
    [JsonPropertyName("maxItemsPerSweep")]
    public int MaxItemsPerSweep { get; set; } = 200;

    /// <summary>Maximale Body-Länge im persistierten MD (KB). Längere Bodies werden abgeschnitten mit Hinweis.</summary>
    [Description("Maximale Body-Laenge im persistierten MD (KB). Laengere Bodies werden abgeschnitten mit Hinweis.")]
    [JsonPropertyName("bodyTruncateKB")]
    public int BodyTruncateKB { get; set; } = 256;

    /// <summary>Konfiguration für die simple HTML→Markdown-Konvertierung der Mail-Bodies.</summary>
    [Description("Sub-Konfiguration fuer HTML->Markdown-Konvertierung in Mail-Bodies.")]
    [JsonPropertyName("htmlToMarkdown")]
    public HtmlToMarkdownOptions HtmlToMarkdown { get; set; } = new();

    /// <summary>
    /// Liefert den Default-Pfad für <c>outlook-seen.json</c>:
    /// <c>%APPDATA%/AiRecall/outlook-seen.json</c> (siehe <see cref="ConfigLoader.AppDataSubdirectory"/>).
    /// </summary>
    public static string DefaultSeenStatePath() => Path.Combine(
        ConfigLoader.AppDataSubdirectory,
        DefaultSeenStateFileName);
}

/// <summary>
/// Konfiguration der simplen HTML→Markdown-Konvertierung in OutlookAppReader
/// (Spec 0004 Iter. 3 — kein ReverseMarkdown, eigene simple Strip-Logik).
/// </summary>
public sealed class HtmlToMarkdownOptions
{
    /// <summary><c>&lt;a href="X"&gt;Y&lt;/a&gt;</c> → <c>[Y](X)</c>.</summary>
    [Description("<a href='X'>Y</a> -> [Y](X).")]
    [JsonPropertyName("preserveLinks")]
    public bool PreserveLinks { get; set; } = true;

    /// <summary><c>&lt;br&gt;</c>, <c>&lt;/p&gt;</c>, <c>&lt;/div&gt;</c> → Zeilenumbruch.</summary>
    [Description("<br>, </p>, </div> -> Zeilenumbruch.")]
    [JsonPropertyName("preserveLineBreaks")]
    public bool PreserveLineBreaks { get; set; } = true;

    /// <summary><c>&lt;img&gt;</c>-Tags komplett entfernen (Tracking-Pixel-Schutz).</summary>
    [Description("<img>-Tags komplett entfernen (Tracking-Pixel-Schutz).")]
    [JsonPropertyName("stripImages")]
    public bool StripImages { get; set; } = true;
}
