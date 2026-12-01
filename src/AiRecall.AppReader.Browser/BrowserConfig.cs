using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.Browser;

/// <summary>
/// Browser-Plugin-Settings (Spec 0020 §Plugin-Settings). Die Klasse liegt im
/// Plugin, nicht im Core.
/// </summary>
public sealed class BrowserConfig
{
    [Description("Maximaler Browser-Text (KB), der aus dem DOM extrahiert wird.")]
    [JsonPropertyName("maxTextLengthKB")]
    public int MaxTextLengthKB { get; set; } = 50;

    /// <summary>Chrome DevTools Protocol Anbindung (optional, erfordert Browser-Start mit <c>--remote-debugging-port</c>).</summary>
    [Description("Sub-Konfiguration fuer Chrome DevTools Protocol (CDP).")]
    [JsonPropertyName("cdp")]
    public CdpConfig Cdp { get; set; } = new();

    /// <summary>
    /// ReverseMarkdown-Konfiguration für die HTML→Markdown-Konvertierung.
    /// Wirkt unabhängig vom CDP-Gate; alle Felder sind optional und fallen auf
    /// die <see cref="MarkdownSettings"/>-Defaults zurück.
    /// </summary>
    [Description("Sub-Konfiguration fuer ReverseMarkdown (HTML->MD-Konvertierung).")]
    [JsonPropertyName("markdown")]
    public MarkdownSettings Markdown { get; set; } = new();
}

/// <summary>CDP-Anbindung (Chrome DevTools Protocol) des Browser-Plugins.</summary>
public sealed class CdpConfig
{
    /// <summary>
    /// Wenn <c>false</c> (Default), wird der CDP-Pfad übersprungen und der Browser-Reader
    /// fällt direkt auf UIA zurück. Aktivieren nur, wenn Browser/Edge mit
    /// <c>--remote-debugging-port=9222</c> gestartet wurde.
    /// </summary>
    [Description("CDP aktivieren. Erfordert Browser-Start mit --remote-debugging-port=9222. Default: false.")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = false;

    /// <summary>CDP-HTTP-Endpoint, typisch <c>http://localhost:9222</c>.</summary>
    [Description("CDP-HTTP-Endpoint, typisch http://localhost:9222.")]
    [JsonPropertyName("endpoint")]
    public string Endpoint { get; set; } = "http://localhost:9222";

    /// <summary>Timeout (ms) für HTTP-Lookup + WebSocket-Roundtrip.</summary>
    [Description("Timeout (ms) fuer HTTP-Lookup + WebSocket-Roundtrip.")]
    [JsonPropertyName("timeoutMs")]
    public int TimeoutMs { get; set; } = 1500;
}

/// <summary>
/// Optionale ReverseMarkdown-Einstellungen mit stabilen JSON-Namen.
/// Ungesetzte Felder werden nicht in den Converter geschrieben → die Library-Defaults
/// bleiben erhalten. Enums werden als Strings in JSON erwartet (case-insensitive).
/// </summary>
public sealed class MarkdownSettings
{
    /// <summary>
    /// Wie unbekannte HTML-Tags behandelt werden:
    /// <c>"PassThrough"</c> (Default), <c>"Drop"</c>, <c>"Bypass"</c>, <c>"Raise"</c>.
    /// </summary>
    [Description("Wie unbekannte HTML-Tags behandelt werden: 'PassThrough' (Default) / 'Drop' / 'Bypass' / 'Raise'.")]
    [JsonPropertyName("unknownTags")]
    public string? UnknownTags { get; set; }

    /// <summary>GitHub-Flavored-Markdown (Tabellen, fenced code, etc.). Default: <c>false</c>.</summary>
    [Description("GitHub-Flavored-Markdown (Tabellen, fenced code, etc.). null = Library-Default (false).")]
    [JsonPropertyName("githubFlavored")]
    public bool? GithubFlavored { get; set; }

    /// <summary>HTML-Kommentare vor Konvertierung entfernen. Library-Default: <c>false</c>.</summary>
    [Description("HTML-Kommentare vor Konvertierung entfernen. null = Library-Default (false).")]
    [JsonPropertyName("removeComments")]
    public bool? RemoveComments { get; set; }

    /// <summary>
    /// Erlaubte URI-Schemes für <c>&lt;a href&gt;</c>. Null oder eine leere Liste
    /// aktiviert keine Scheme-Whitelist.
    /// </summary>
    [Description("Erlaubte URI-Schemes fuer <a href>. Null oder leer = keine Scheme-Whitelist.")]
    [JsonPropertyName("whitelistUriSchemes")]
    public List<string>? WhitelistUriSchemes { get; set; }

    /// <summary>
    /// Smarte Href-Behandlung (URL-Dekodierung, Whitespaces). Default: <c>false</c>.
    /// </summary>
    [Description("Smarte Href-Behandlung (URL-Dekodierung, Whitespaces).")]
    [JsonPropertyName("smartHrefHandling")]
    public bool? SmartHrefHandling { get; set; }

    /// <summary>
    /// Tabellen ohne Header-Zeile: <c>"Default"</c> oder <c>"EmptyRow"</c>.
    /// </summary>
    [Description("Tabellen ohne Header-Zeile: 'Default' / 'EmptyRow'.")]
    [JsonPropertyName("tableWithoutHeaderRowHandling")]
    public string? TableWithoutHeaderRowHandling { get; set; }

    /// <summary>
    /// Bullet-Character für unsortierte Listen. Als einzelnes Zeichen oder String;
    /// bei leerem Wert fällt die Library auf <c>'-'</c> zurück.
    /// </summary>
    [Description("Bullet-Character fuer unsortierte Listen. Leer = Library-Default ('-').")]
    [JsonPropertyName("listBulletChar")]
    public string? ListBulletChar { get; set; }

    /// <summary>Default-Sprache für Code-Blöcke (z. B. <c>"text"</c>, <c>"bash"</c>).</summary>
    [Description("Default-Sprache fuer Code-Bloecke (z.B. 'text', 'bash').")]
    [JsonPropertyName("defaultCodeBlockLanguage")]
    public string? DefaultCodeBlockLanguage { get; set; }
}
