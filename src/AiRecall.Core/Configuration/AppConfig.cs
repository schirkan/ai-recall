using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

using AiRecall.Core.Audio;

namespace AiRecall.Core.Configuration;

/// <summary>
/// App-spezifische Einstellungen, die nicht zu einer anderen Feature-Gruppe
/// (Trigger, OCR, Audio, Transcription, App-Reader) gehören (Spec 0016).
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// <c>true</c> → beim ersten Start der TrayApp (keine User-Config vorhanden)
    /// wird der Settings-Dialog automatisch modal angezeigt.
    /// User kann das in den Settings selbst auf <c>false</c> setzen, um den
    /// Dialog explizit zu unterdrücken (Use-Case: stille Erstinstallation via
    /// Deployment-Script). Default: <c>true</c>.
    /// </summary>
    [Description("Erste-Schritte-Dialog beim ersten Start anzeigen, wenn keine User-Config existiert (Spec 0016).")]
    public bool FirstRun { get; set; } = true;
}

/// <summary>
/// Root configuration object loaded from JSON (see <see cref="ConfigLoader"/>).
/// All sections have safe defaults; missing properties fall back to those.
/// </summary>
public sealed class AppConfig
{
    [JsonPropertyName("capture")]
    public CaptureConfig Capture { get; set; } = new();

    [JsonPropertyName("screenRecorder")]
    public ScreenRecorderConfig ScreenRecorder { get; set; } = new();

    [JsonPropertyName("ocr")]
    public OcrConfig Ocr { get; set; } = new();

    [JsonPropertyName("logging")]
    public LoggingConfig Logging { get; set; } = new();

    [JsonPropertyName("appReader")]
    public AppReaderConfig AppReader { get; set; } = new();

    /// <summary>
    /// Trigger-Pipeline-Konfiguration (Spec 0005). Setzt Defaults für
    /// <c>SetWinEventHook</c>-basierte Trigger, Heartbeat-Polling, Throttle,
    /// Dedup-Logik und Class-/Process-Blacklist.
    /// </summary>
    [JsonPropertyName("trigger")]
    public TriggerConfig Trigger { get; set; } = new();

    /// <summary>Async-Conversion-Pipeline (Spec 0007).</summary>
    [JsonPropertyName("conversion")]
    public ConversionConfig Conversion { get; set; } = new();

    /// <summary>
    /// Audio-Recording-Konfiguration (Spec 0013 v0.3, MVP 3 Audio Notes).
    /// Default <c>enabled=false</c> (Privacy-First).
    /// </summary>
    [JsonPropertyName("audio")]
    public AudioConfig Audio { get; set; } = new();

    /// <summary>
    /// Transkriptions-Provider-Konfiguration (Spec 0013 v0.3 §5.4). Stellt
    /// Provider-Auswahl (Azure Speech / Deepgram) und API-Key bereit.
    /// Default <c>enabled=false</c> (Privacy-First).
    /// </summary>
    [JsonPropertyName("transcription")]
    public TranscriptionConfig Transcription { get; set; } = new();

    /// <summary>App-spezifische Einstellungen (Spec 0016 — First-Run-Dialog).</summary>
    [Description("App-spezifische Einstellungen (z. B. First-Run-Dialog beim ersten Start).")]
    [JsonPropertyName("app")]
    public AppSettings App { get; set; } = new();
}

public sealed class AppReaderConfig
{
    /// <summary>Master-Switch: wenn <c>false</c>, werden keine App-Reader ausgeführt.</summary>
    [Description("Master-Switch: false = keine App-Reader aktiv (nur Titel-Capture).")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>Verzeichnis mit <c>AiRecall.AppReader.*.dll</c>. Relativ =&gt; <c>AppContext.BaseDirectory</c>.</summary>
    [Description("Verzeichnis mit AiRecall.AppReader.*.dll-Plugins. '.' = neben der EXE.")]
    [JsonPropertyName("pluginPath")]
    public string PluginPath { get; set; } = ".";

    /// <summary>
    /// Plugin-spezifische Settings (Spec 0020 §Plugin-Settings).
    /// <para>
    /// Der Core definiert KEINE plugin-spezifischen Settings-Klassen mehr. Die
    /// Klassen liegen ausschliesslich in den Plugins; hier stehen nur ihre
    /// JSON-Teilbaeume (Key = Plugin-Key, z. B. <c>"teams"</c>).
    /// </para>
    /// <para>
    /// Die Teilbaeume werden via <c>[JsonExtensionData]</c> direkt unter
    /// <c>appReader</c> gelesen/geschrieben — die bestehende Config-Struktur
    /// (<c>appReader.teams</c>, <c>appReader.outlook</c>, …) bleibt damit
    /// unveraendert und abwaertskompatibel.
    /// </para>
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> PluginSettings { get; set; }
        = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class CaptureConfig
{
    [Description("Wurzelverzeichnis fuer Capture-Dateien. Relativ => AppContext.BaseDirectory.")]
    [JsonPropertyName("rootPath")]
    public string RootPath { get; set; } = "capture";

    [Description("Screenshot-Format: 'png' (Default) / 'jpg' / 'webp'. Screenshot-Funktion ist inaktiv (Spec 0005 ist capture-frei).")]
    [JsonPropertyName("screenshotFormat")]
    public string ScreenshotFormat { get; set; } = "png";
}

/// <summary>
/// Async-Conversion-Pipeline-Konfiguration (Spec 0007 v0.4 final).
/// Steuert das Verhalten des <c>ConversionWorker</c>.
/// </summary>
public sealed class ConversionConfig
{
    /// <summary>Globaler Toggle. false = keine Async-Conversion.</summary>
    [Description("Globaler Toggle. false = keine Async-Conversion (nur Title-Capture).")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>Maximale MD-Laenge (KB) pro Konvertierung.</summary>
    [Description("Maximale Markdown-Laenge pro Konvertierung (KB). Laenger = abgeschnitten mit Hinweis.")]
    [JsonPropertyName("maxTextKB")]
    public int MaxTextKB { get; set; } = 64;

    /// <summary>Max. parallele Conversion-Tasks im Worker-Pool.</summary>
    [Description("Max. parallele Conversion-Tasks im Worker-Pool (Concurrency-Level).")]
    [JsonPropertyName("batchSize")]
    public int BatchSize { get; set; } = 2;

    /// <summary>Pro-Capture-Timeout (Sekunden).</summary>
    [Description("Pro-Capture-Timeout fuer Conversion (Sekunden). 0 = kein Timeout.")]
    [JsonPropertyName("conversionTimeoutSeconds")]
    public int ConversionTimeoutSeconds { get; set; } = 30;
}

// Hinweis: OcrConfig existiert bereits separat (Root-Level "ocr"-Property in AppConfig).
// OCR-spezifische Felder (engine, languages, tessDataPath) bleiben dort.
// Conversion.ocr.* wird in Schritt 4 ergaenzt, falls noetig.

public sealed class ScreenRecorderConfig
{
    [Description("Min-Intervall zwischen Captures fuer dasselbe HWND (Millisekunden).")]
    [JsonPropertyName("throttleMs")]
    public int ThrottleMs { get; set; } = 1000;

    [Description("Periodischer Capture-Trigger in Millisekunden. 0 = deaktiviert. Sinnvoll: 3000-10000 fuer Video/Slideshows.")]
    [JsonPropertyName("periodicCaptureMs")]
    public int PeriodicCaptureMs { get; set; } = 0;

    /// <summary>Process names (case-insensitive substring) to skip.</summary>
    [Description("Prozess-Namen (case-insensitive substring), die periodisch ignoriert werden.")]
    [JsonPropertyName("ignoreApps")]
    public List<string> IgnoreApps { get; set; } = new();

    /// <summary>URL substrings (case-insensitive) to skip when an app context URL is known.</summary>
    [Description("URL-Substrings (case-insensitive) zum Ignorieren bekannter App-URLs. Z.B. 'about:blank'.")]
    [JsonPropertyName("ignoreUrls")]
    public List<string> IgnoreUrls { get; set; } = new();

    /// <summary>Window title substrings (case-insensitive) to skip.</summary>
    [Description("Window-Titel-Substrings (case-insensitive), die periodisch ignoriert werden.")]
    [JsonPropertyName("ignoreWindowTitles")]
    public List<string> IgnoreWindowTitles { get; set; } = new();
}

public sealed class OcrConfig
{
    [Description("OCR-Engine. Default 'tesseract' (die einzige aktuell unterstuetzte Implementierung).")]
    [JsonPropertyName("engine")]
    public string Engine { get; set; } = "tesseract";

    [Description("Tesseract-Sprachpakete (z.B. 'deu', 'eng', 'fra'). Reihenfolge = Lese-Prioritaet.")]
    [JsonPropertyName("languages")]
    public List<string> Languages { get; set; } = new() { "deu", "eng" };

    /// <summary>Path to the tessdata directory. Relative paths resolve to AppContext.BaseDirectory.</summary>
    [Description("Pfad zum tessdata-Verzeichnis. Relativ => AppContext.BaseDirectory. Auch %LOCALAPPDATA%\\AiRecall\\tessdata wird probiert.")]
    [JsonPropertyName("tessDataPath")]
    public string TessDataPath { get; set; } = "tessdata";

    /// <summary>
    /// Wenn <c>true</c> (Default), fragt die TrayApp beim ersten Start
    /// (bzw. wenn tessdata fehlt) nach, ob die Dateien automatisch
    /// heruntergeladen werden sollen. Spec 0012.
    /// </summary>
    [Description("true: TrayApp fragt ob tessdata automatisch heruntergeladen werden soll (Spec 0012).")]
    [JsonPropertyName("autoDownloadTessdata")]
    public bool AutoDownloadTessdata { get; set; } = true;
}

public sealed class LoggingConfig
{
    [JsonPropertyName("level")]
    public string Level { get; set; } = "info";

    /// <summary>Log directory. <c>null</c> disables file logging. Relative paths resolve to AppContext.BaseDirectory.</summary>
    [Description("Log-Verzeichnis. null = kein File-Logging. Relativ => AppContext.BaseDirectory.")]
    [JsonPropertyName("path")]
    public string? Path { get; set; } = "logs";
}

/// <summary>
/// Trigger-Pipeline-Konfiguration (Spec 0005). Werte, die hier nicht gesetzt
/// sind, fallen auf die dokumentierten Defaults zurück.
/// </summary>
public sealed class TriggerConfig
{
    /// <summary>Master-Switch. <c>false</c> deaktiviert die gesamte Pipeline.</summary>
    [Description("Master-Switch. false = gesamte Trigger-Pipeline deaktiviert.")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    /// <summary>Min-Intervall zwischen Captures für dasselbe HWND (ms). Spec 0005 §Konfiguration.</summary>
    [Description("Min-Intervall zwischen Captures fuer dasselbe HWND (Millisekunden).")]
    [JsonPropertyName("throttleMs")]
    public int ThrottleMs { get; set; } = 500;

    /// <summary>Max 1 Capture pro App pro Zeitfenster (Sekunden). Spec 0005 §Konfiguration.</summary>
    [Description("Max 1 Capture pro App pro Zeitfenster (Sekunden).")]
    [JsonPropertyName("throttlePerAppSeconds")]
    public int ThrottlePerAppSeconds { get; set; } = 2;

    /// <summary>Heartbeat-Polling-Fallback (Sekunden). <c>0</c> deaktiviert den Heartbeat.</summary>
    [Description("Heartbeat-Polling-Fallback (Sekunden). 0 = deaktiviert. Sinnvoll: 15-60.")]
    [JsonPropertyName("heartbeatIntervalSeconds")]
    public int HeartbeatIntervalSeconds { get; set; } = 30;

    /// <summary>Granular pro Win32-Event-Typ ein-/ausschalten.</summary>
    [Description("Sub-Konfiguration fuer Win32-Event-Auswahl.")]
    [JsonPropertyName("winEvents")]
    public WinEventSubscription WinEvents { get; set; } = new();

    /// <summary>Blacklist für Window-Klassen und Prozess-Namen.</summary>
    [Description("Sub-Konfiguration fuer Trigger-Blacklist (Window-Klassen, Prozesse, Titel).")]
    [JsonPropertyName("blacklist")]
    public TriggerBlacklist Blacklist { get; set; } = new();
}

/// <summary>
/// Welche Win32-Events subskribiert werden. Spec 0005 §Trigger-Quellen.
/// <c>Selection</c> ist bewusst nicht enthalten (Diskussion 2026-07-04 Punkt 2).
/// </summary>
public sealed class WinEventSubscription
{
    /// <summary><c>EVENT_SYSTEM_FOREGROUND</c> — Haupttrigger für Fensterwechsel.</summary>
    [Description("EVENT_SYSTEM_FOREGROUND - Haupttrigger fuer Fensterwechsel. Sollte immer true sein.")]
    [JsonPropertyName("foreground")]
    public bool Foreground { get; set; } = true;

    /// <summary><c>EVENT_OBJECT_FOCUS</c> — Fokus innerhalb des Fensters.</summary>
    [Description("EVENT_OBJECT_FOCUS - Fokus-Wechsel innerhalb des Fensters.")]
    [JsonPropertyName("focus")]
    public bool Focus { get; set; } = true;

    /// <summary><c>EVENT_OBJECT_NAMECHANGE</c> — Titel/URL geändert.</summary>
    [Description("EVENT_OBJECT_NAMECHANGE - Titel/URL aendert sich.")]
    [JsonPropertyName("nameChange")]
    public bool NameChange { get; set; } = true;

    /// <summary><c>EVENT_OBJECT_VALUECHANGE</c> — Inhalt geändert.</summary>
    [Description("EVENT_OBJECT_VALUECHANGE - Inhalt aendert sich (kann viele Events feuern).")]
    [JsonPropertyName("valueChange")]
    public bool ValueChange { get; set; } = true;

    /// <summary><c>EVENT_OBJECT_SCROLL</c> — Scroll-Bewegung.</summary>
    [Description("EVENT_OBJECT_SCROLL - Scroll-Bewegung (kann viele Events feuern).")]
    [JsonPropertyName("scroll")]
    public bool Scroll { get; set; } = true;

    /// <summary><c>EVENT_SYSTEM_MENUPOPUPSTART</c> — Menü/Kontextmenü geöffnet.</summary>
    [Description("EVENT_SYSTEM_MENUPOPUPSTART - Menue/Kontextmenue wird geoeffnet.")]
    [JsonPropertyName("menuPopup")]
    public bool MenuPopup { get; set; } = true;
}

/// <summary>
/// Blacklist für Win32-Window-Klassen, Prozess-Namen und Window-Titel
/// (Spec 0005 §Sonderfälle + Bug-Bash 2026-07-05 TrayApp-Blacklist).
/// </summary>
public sealed class TriggerBlacklist
{
    /// <summary>Default: Tooltips + Notification-Overflow.</summary>
    [Description("Win32-Window-Klassen (case-sensitive), die ignoriert werden. Default: tooltips_class32 + NotifyIconOverflowWindow.")]
    [JsonPropertyName("windowClasses")]
    public List<string> WindowClasses { get; set; } = new() { "tooltips_class32", "NotifyIconOverflowWindow" };

    /// <summary>Prozess-Namen (case-insensitive substring), die ignoriert werden.</summary>
    [Description("Prozess-Namen (case-insensitive substring), die ignoriert werden. Z.B. 'csrss', 'lsass'.")]
    [JsonPropertyName("processes")]
    public List<string> Processes { get; set; } = new();

    /// <summary>
    /// Window-Titel (case-insensitive substring), die ignoriert werden.
    /// Default: "AiRecall - " — matcht SettingsDialog ("AiRecall - Settings")
    /// und LogviewerWindow ("AiRecall - Live Logviewer") sowie alle
    /// zukünftigen TrayApp-Fenster mit dem Prefix-Kontrakt.
    /// </summary>
    [Description("Window-Titel (case-insensitive substring), die ignoriert werden. Default: 'AiRecall - ' schuetzt eigene TrayApp-Fenster.")]
    [JsonPropertyName("windowTitles")]
    public List<string> WindowTitles { get; set; } = new() { "AiRecall - " };
}

/// <summary>
/// Transkriptions-Provider-Konfiguration (Spec 0013 v0.3 §5.4, MVP 3 Audio Notes).
/// Beide Provider (Azure Speech + Deepgram) koennen konfiguriert werden; die
/// Auswahl zur Laufzeit erfolgt ueber <see cref="Provider"/>.
/// </summary>
public sealed class TranscriptionConfig
{
    /// <summary>
    /// Privacy-First-Toggle. Default <c>false</c> — nichts wird transkribiert,
    /// bevor der User es explizit aktiviert.
    /// </summary>
    [Description("true: Transkription aktiv (Spec 0013 v0.3 §5). Default false (Privacy-First).")]
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Provider-Auswahl: <c>"azure-speech"</c> oder <c>"deepgram"</c>. Fallback
    /// auf <c>"azure-speech"</c>, wenn der Wert unbekannt ist.
    /// </summary>
    [Description("Provider: 'azure-speech' oder 'deepgram'. Fallback: 'azure-speech'.")]
    [JsonPropertyName("provider")]
    public string Provider { get; set; } = "azure-speech";

    /// <summary>API-Key fuer den gewaehlten Provider (verschluesselt at rest — TODO v0.4).</summary>
    [Description("API-Key fuer den Provider (Azure Cognitive Services oder Deepgram).")]
    [JsonPropertyName("apiKey")]
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Azure-spezifisch: Region (z. B. westeurope, eastus).</summary>
    [Description("Azure-Region (nur fuer 'azure-speech').")]
    [JsonPropertyName("azureRegion")]
    public string AzureRegion { get; set; } = "westeurope";

    /// <summary>Deepgram-spezifisch: API-Endpoint.</summary>
    [Description("Deepgram-Endpoint (nur fuer 'deepgram').")]
    [JsonPropertyName("deepgramEndpoint")]
    public string DeepgramEndpoint { get; set; } = "https://api.deepgram.com";

    /// <summary>ISO-639-2-Sprachcode fuer die Transkription (deu, eng, ...).</summary>
    [Description("ISO-639-2 Sprachcode (deu, eng, ...).")]
    [JsonPropertyName("defaultLanguage")]
    public string DefaultLanguage { get; set; } = "deu";

    /// <summary>Cap fuer die Anzahl der Provider-Speaker-IDs (S0..SN-1).</summary>
    [Description("Max-Speakers fuer Diarization (1-32, Default 8).")]
    [JsonPropertyName("maxSpeakers")]
    public int MaxSpeakers { get; set; } = 8;
}

