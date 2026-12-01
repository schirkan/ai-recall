# Spec 0020 — Plugin-eigene Settings und Settings-UI

- **Status:** Implementiert und lokal verifiziert
- **Owner:** AI Recall
- **Datum:** 2026-12-01
- **Ausloeser:** Martin-Direktive 2026-12-01: „Ja. Und ergänze das plugin interface um
  die plugin settings, sodass der core diese klassen nicht kennt / definiert. Sie sollen
  nur in den plugins definiert sein. Gleiches soll für die plugin settings forms gelten.
  (Also das plugin spezifische settings form ui)"

Die Konfigurations-Klassen der App-Reader-Plugins liegen nicht mehr im Core,
sondern ausschliesslich im jeweiligen Plugin. Dasselbe gilt fuer die
Settings-Formulare: jedes Plugin liefert seine eigene UI fuer seine Settings.

## Motivation

Bis Spec 0020 lag die komplette Plugin-Konfiguration im Core:

- `AiRecall.Core/Configuration/AppConfig.cs` definierte `OutlookConfig`,
  `BrowserConfig`, `CdpConfig`, `MarkdownSettings`, `NotepadConfig`,
  `DocumentsConfig`, `PdfConfig`, `OneNoteConfig`, `TeamsConfig` und
  `HtmlToMarkdownOptions` — also Klassen, die nur ein einzelnes Plugin
  betreffen.
- `AppReaderConfig` hatte dafuer typisierte Properties
  (`appReader.outlook`, `appReader.browser`, …). Ein neues Plugin erforderte
  eine Core-Aenderung (Klasse + Property + Section-Descriptor).
- Der Settings-Dialog (`SettingsDialog`) erzeugte die Formulare per Reflection
  aus den Core-Typen. Plugin-spezifische UI war nicht moeglich.
- `Audio`, `Transcription` und `App` waren ueberhaupt nicht im Dialog
  sichtbar, obwohl `audio.enabled` das Privacy-Gate der Aufnahme ist.

## Neue Vertragsstruktur

### Plugin-Interface

`IAppReader` (in `AiRecall.AppReader.Base`) bekommt ein optionales Member:

```csharp
IAppReaderSettingsProvider? Settings => null;
```

### Settings-Provider (`IAppReaderSettingsProvider`)

```csharp
public interface IAppReaderSettingsProvider
{
    string SettingsKey { get; }            // "teams" (JSON-Key unter appReader)
    string SettingsDisplayName { get; }    // "Teams" (TreeView-Label)
    Type SettingsType { get; }             // plugin-eigene Settings-Klasse
    object SettingsInstance { get; }       // lebende Instanz
    void LoadSettings(JsonNode? node);     // Teilbaum -> Instanz
    JsonNode SaveSettings();               // Instanz -> Teilbaum
}
```

Die Basisklasse `AppReaderBase<TConfig>` implementiert das Interface fuer
Reader mit eigenen Settings; die konkrete Settings-Klasse (`TConfig`) ist
plugin-lokal.

### Settings-UI (`IAppReaderSettingsPanelProvider`)

Optionaler zweiter Vertrag: ein Plugin kann sein eigenes Formular liefern.

```csharp
public interface IAppReaderSettingsPanelProvider
{
    Control CreateSettingsPanel(object settingsInstance);
}
```

Der Dialog uebergibt eine **Arbeitskopie** der Settings-Instanz; das Panel
muss diese Instanz bearbeiten. Liefert ein Plugin kein eigenes Panel, greift
der generische Builder `SettingsPanelBuilder` (im Plugin-SDK
`AiRecall.AppReader.Base`) — die Plugins nutzen ihn fuer ihre eigene UI, der
Dialog nutzt ihn fuer die Core-Sektionen.

## Persistenz: weiterhin eine Datei

Die Plugin-Settings bleiben in **derselben** User-Config-Datei
(`%APPDATA%/AiRecall/config.json`). Der Core kennt die Klassen nicht mehr,
kann aber die JSON-Teilbaeume generisch halten:

```csharp
public sealed class AppReaderConfig
{
    [JsonPropertyName("enabled")] public bool Enabled { get; set; } = true;
    [JsonPropertyName("pluginPath")] public string PluginPath { get; set; } = ".";

    [JsonExtensionData]
    public Dictionary<string, JsonElement> PluginSettings { get; set; } = new();
}
```

`[JsonExtensionData]` bewahrt die bestehende JSON-Struktur: `appReader.teams`,
`appReader.outlook`, … bleiben genau dort, wo sie bisher waren. Bestehende
Config-Dateien laden ohne Migration.

Der Datenaustausch laeuft ueber `AppReaderSettingsBridge`:

- `LoadIntoPlugins(registry, config)` — Teilbaeume aus der Config in die
  lebenden Plugin-Instanzen (wird beim Registry-Aufbau ausgefuehrt).
- `SaveFromPlugins(registry, config)` — Plugin-Instanzen zurueck in die Config
  (wird vor dem Speichern ausgefuehrt).

## Meeting-Capability statt Teams-Abhaengigkeit

Der Trigger referenzierte previously `AiRecall.AppReader.Teams` direkt
(`TeamsConfig`, `MeetingPresenceSnapshot`, `TeamsAppReaderProbe`). Jetzt:

- `MeetingPresenceSnapshot` und `MeetingPresenceStateChangedEventArgs` liegen
  im Plattform-Contract `AiRecall.AppReader.Base`.
- `IMeetingPresenceSource` beschreibt die Faehigkeit
  (`Enabled`, `AutoRecordMeetings`, `MinMeetingDurationSeconds`,
  `PresencePollIntervalSeconds`, `GetSnapshotAsync`).
- Das Teams-Plugin implementiert den Vertrag; der Trigger fragt ihn ueber
  `AppReaderRegistry.MeetingPresenceSource` ab.
- `AiRecall.Trigger` hat **keine** Projekt-Referenz mehr auf
  `AiRecall.AppReader.Teams`.

## Enum-Settings

Drei Felder waren `string`, obwohl sie eine feste Auswahl haben. Sie sind jetzt
Enums und werden im Dialog als ComboBox gerendert:

| Plugin | Feld | Enum | Werte |
| --- | --- | --- | --- |
| Teams | `preferredStrategy` | `TeamsPreferredStrategy` | `Cdp`, `Uia`, `Auto` |
| OneNote | `hierarchyDepth` | `OneNoteHierarchyDepth` | `PageOnly`, `PageAndSection`, `PageAndSectionAndNotebook` |
| OneNote | `activePageStrategy` | `OneNoteActivePageStrategy` | `WindowsApi`, `HierarchyXml`, `Auto` |

JSON: camelCase beim Schreiben (`"auto"`), case-insensitiv beim Lesen — die
bisherigen PascalCase-Werte (`"Auto"`, `"PageAndSection"`) bleiben lesbar.

## Dialog-Aenderung

Der Dialog zeigt jetzt alle Top-Level-Sektionen inklusive `Audio`,
`Transcription` und `App`:

```
Capture | Screen Recorder | OCR | Logging | Audio | Transcription | App
        | App Reader (> Plugin-Sektionen) | Trigger | Conversion
```

Die Plugin-Sektionen stammen aus dem Registry; ihre Inhalte kommen aus der
plugin-eigenen UI (oder generisch). Beim Speichern werden die Arbeitskopien in
die Plugin-Instanzen zurueckgeschrieben und die Teilbaeume in die Config
uebernommen — es bleibt bei **einer** Datei.

## Betroffene Dateien

| Bereich | Aenderung |
| --- | --- |
| `AiRecall.AppReader.Base` | `IAppReaderSettingsProvider`, `IAppReaderSettingsPanelProvider`, `IMeetingPresenceSource`, `MeetingPresence`, `AppReaderSettings`, `AppReaderSettingsBridge`, `SettingsPanelBuilder` (+ `PropertyEditorFactory`), `AppReaderBase<TConfig>` |
| `AiRecall.Core` | `AppConfig.cs` ohne Plugin-Klassen, `AppReaderConfig.PluginSettings`, neues `ConfigJson` (gemeinsame JSON-Optionen) |
| Plugins | Settings-Klassen + Provider + eigene UI je Plugin; Reader nutzen `PluginSettings` statt `context.Config.AppReader.*` |
| `AiRecall.Trigger` | kein Teams-Referenz mehr, `ConfigSchemaReflection` mit Registry, `ConfigSerializer` nutzt `ConfigJson.Options` |
| `AiRecall.TrayApp` | `SettingsDialog` mit Plugin-Sektionen und Audio/Transcription/App |

## Tests

- `PluginSettingsContractTests` (neu): Core kennt keine Plugin-Klassen, Keys
  stabil, Bag liest bestehende Config-Dateien, Bridge laedt/speichert,
  Enum-Werte case-insensitiv, default-config.json lesbar.
- `ConfigSchemaReflectionTests`: 10 Top-Level-Sektionen, Plugin-Sektionen nur
  mit Registry.
- Bestehende Reader-Tests nutzen jetzt `reader.SettingsInstance` bzw.
  `reader.PluginSettings` statt `config.AppReader.<plugin>`.
