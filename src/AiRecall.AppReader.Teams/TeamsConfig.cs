using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.Teams;

/// <summary>
/// Teams-Plugin-Settings (Spec 0011, Spec 0020 §Plugin-Settings).
/// <para>
/// Pattern: analog Outlook (Spec 0004 Iter. 3) und OneNote (Spec 0010),
/// aber ohne COM-Late-Binding (Modern Teams ist Electron-basiert).
/// </para>
/// </summary>
public sealed class TeamsConfig
{
    /// <summary>Master-Switch. <c>false</c> liefert der Reader immer <c>null</c>.</summary>
    [Description("Master-Switch. false = Teams-Reader deaktiviert.")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Maximale Laenge des Chat-Contents im Markdown (KB). Laenger = abgeschnitten
    /// mit Hinweis-Block am Ende.
    /// </summary>
    [Description("Maximale Laenge des Teams-Chat-Contents im Markdown (KB).")]
    [JsonPropertyName("maxContentKB")]
    public int MaxContentKB { get; set; } = 512;

    /// <summary>
    /// Wenn <c>true</c>: CDP-Pfad bevorzugt wenn Endpoint erreichbar.
    /// Bei <c>false</c>: immer UIA-only (kein WebSocket, schneller, weniger Inhalt).
    /// </summary>
    [Description("true: CDP bevorzugt wenn erreichbar. false: immer UIA-only.")]
    [JsonPropertyName("useCdpIfAvailable")]
    public bool UseCdpIfAvailable { get; set; } = true;

    /// <summary>CDP-HTTP-Endpoint, typisch <c>http://localhost:9222</c>.</summary>
    [Description("CDP-HTTP-Endpoint, typisch http://localhost:9222.")]
    [JsonPropertyName("cdpEndpoint")]
    public string CdpEndpoint { get; set; } = "http://localhost:9222";

    /// <summary>Timeout (ms) fuer CDP-HTTP-Discovery + WebSocket-Roundtrip.</summary>
    [Description("Timeout (ms) fuer CDP-HTTP-Discovery + WebSocket-Roundtrip.")]
    [JsonPropertyName("cdpTimeoutMs")]
    public int CdpTimeoutMs { get; set; } = 1500;

    /// <summary>
    /// Strategy-Preference:
    /// <see cref="TeamsPreferredStrategy.Cdp"/> (nur CDP, scheitert wenn nicht erreichbar),
    /// <see cref="TeamsPreferredStrategy.Uia"/> (nur UIA),
    /// <see cref="TeamsPreferredStrategy.Auto"/> (CDP bevorzugt, UIA-Fallback).
    /// </summary>
    [Description("Strategy-Preference: Cdp (nur CDP) / Uia (nur UIA) / Auto (CDP bevorzugt, UIA-Fallback).")]
    [JsonPropertyName("preferredStrategy")]
    public TeamsPreferredStrategy PreferredStrategy { get; set; } = TeamsPreferredStrategy.Auto;

    /// <summary>
    /// OnPoll-Intervall in Sekunden. <c>0</c> (Default) = Read-only,
    /// kein Background-Poll. Teams ist Chat-orientiert, Capture reagiert
    /// auf Foreground-Event (User oeffnet neues Chat-Tab).
    /// </summary>
    [Description("OnPoll-Intervall in Sekunden. 0 (Default) = Read-only, kein Background-Poll.")]
    [JsonPropertyName("pollIntervalSeconds")]
    public int PollIntervalSeconds { get; set; } = 0;

    /// <summary>
    /// Chat-Title-Patterns (case-insensitive substring), die ignoriert werden.
    /// Nuetzlich fuer Meeting-Chats oder Status-Bots.
    /// </summary>
    [Description("Chat-Title-Patterns (case-insensitive substring), z.B. fuer Meeting-Chats oder Status-Bots.")]
    [JsonPropertyName("skipChatPatterns")]
    public List<string> SkipChatPatterns { get; set; } = new();

    /// <summary>
    /// Sender-Patterns (case-insensitive substring) als Whitelist.
    /// Leer = alle Sender erfasst. Beispiel: <c>["Alice", "Bob"]</c>
    /// erfasst nur Chats mit Alice/Bob.
    /// </summary>
    [Description("Sender-Patterns (case-insensitive substring) als Whitelist. Leer = alle Sender.")]
    [JsonPropertyName("includeSenderPatterns")]
    public List<string> IncludeSenderPatterns { get; set; } = new();

    // ===== Audio-Notes-MVP3 (Spec 0013 v0.3) ====================================
    // Erweiterung TeamsConfig fuer MeetingPresencePoller. Diese Properties steuern
    // die Auto-Recording-Logik: Polling-Intervall, Mindestdauer, Auto-Record-Toggle.

    /// <summary>
    /// true: AiRecall startet Audio-Recording bei erkanntem Teams-Meeting automatisch.
    /// </summary>
    [Description("true: Auto-Recording bei erkanntem Teams-Meeting (Spec 0013 v0.3).")]
    [JsonPropertyName("autoRecordMeetings")]
    public bool AutoRecordMeetings { get; set; } = true;

    /// <summary>
    /// Mindestdauer eines Meetings in Sekunden. Meetings unter diesem Wert
    /// werden verworfen (Default 30 s, verhindert 5-Sekunden-Test-Meetings).
    /// </summary>
    [Description("Mindestdauer (Sekunden), unter der ein Meeting verworfen wird (Default 30).")]
    [JsonPropertyName("minMeetingDurationSeconds")]
    public int MinMeetingDurationSeconds { get; set; } = 30;

    /// <summary>
    /// Polling-Intervall fuer den MeetingPresencePoller in Sekunden (Default 5).
    /// Niedrigere Werte = schnellere Stop-Erkennung, hoehere Werte = weniger CPU-Last.
    /// </summary>
    [Description("Polling-Intervall (Sekunden) fuer den MeetingPresencePoller (Default 5).")]
    [JsonPropertyName("presencePollIntervalSeconds")]
    public int PresencePollIntervalSeconds { get; set; } = 5;
}

/// <summary>Bevorzugte Content-Strategie des Teams-Readers (Spec 0011).</summary>
public enum TeamsPreferredStrategy
{
    /// <summary>Nur CDP — scheitert, wenn der Endpoint nicht erreichbar ist.</summary>
    Cdp,

    /// <summary>Nur UIA.</summary>
    Uia,

    /// <summary>CDP bevorzugt, UIA als Fallback (Default).</summary>
    Auto
}
