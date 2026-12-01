# Versionshinweise

## Unreleased

- **Einstellungen liegen bei den Plugins: Jeder App-Reader bringt seine eigenen Einstellungen mit.** Die Definitionen (etwa `TeamsConfig` oder `BrowserConfig`) liegen jetzt in der jeweiligen Plugin-Datei statt im Kern. Der Dialog holt sich die Abschnitte beim Öffnen aus dem Plugin; ein Plugin kann für seine Einstellungen eine eigene Oberfläche mitbringen.
- **Einstellungen bleiben in einer Datei:** Alle Werte liegen weiterhin in `%APPDATA%\AiRecall\config.json`, die Plugin-Werte unter `appReader.<plugin>`. Bestehende Konfigurationen werden ohne Migration weiterverwendet, unbekannte Felder bleiben beim Speichern erhalten.
- **Einstellungsdialog vollständig:** Die Bereiche `Audio`, `Transcription` und `App` waren gar nicht sichtbar — jetzt sind alle Abschnitte im Baum erreichbar, auch die Datenschutz-Schalter für Aufnahme und Cloud-Transkription.
- **Auswahlfelder statt Freitext:** Auswahlfelder mit fester Auswahl (`preferredStrategy`, `hierarchyDepth`, `activePageStrategy`) sind echte Auswahllisten; ungültige Werte lassen sich nicht mehr eintippen.
- **Aufnahmetechnik ohne Plugin-Abhängigkeit:** Die Anwendung spricht die Meeting-Erkennung über einen allgemeinen Vertrag an und kennt keine Teams-Klassen mehr; ein Meeting-Plugin kann eigene Einstellungen mitbringen, ohne dass der Kern angepasst werden muss.

[Spec 0020](./specs/0020-plugin-settings-and-ui.md)

## v0.2.2 – 2026-11-29

- **Einheitliche Dateien:** Alle Aufnahmen und App-Reader-Dokumente liegen im selben Schema `{root}/{yyyy-MM-dd}/{source}/{base}{suffix}.md`. Die eigenen Verzeichnisse für Outlook-Mails, OneNote und Teams sind entfallen.
- **Ein Frontmatter:** App-Reader liefern nur noch den Inhalt; Datum, Reader und Attribute schreibt die Anwendung zentral. Jede Markdown-Datei hat genau einen YAML-Block.
- **Weniger Attribute:** Im Frontmatter stehen nur noch Angaben, die den Inhalt identifizieren oder bei der späteren Durchsicht helfen — etwa Absender, Betreff, Ordner, Zeitpunkt, Anhang-Liste und Ungelesen-Status. Reine Technik-Angaben zur Erzeugung und der Zwischentransport für die Texterkennung fehlen.
- **Aufnahmetechnik:** Die Aufnahme von Mikrofon und Systemton nutzt die aktuelle NAudio-3.3-Schnittstelle; die bisherigen veralteten Aufnahme-Klassen sind ersetzt.

[Änderungen seit v0.2.1](https://github.com/schirkan/ai-recall/compare/v0.2.1...v0.2.2)

## v0.2.1 – 2026-11-21

- **Windows-Paket:** Das x64-ZIP enthält genau eine Datei: `AiRecall.exe` (vorher `AiRecall.TrayApp.exe`). Die .NET 10 Desktop Runtime (x64) bleibt erforderlich. Die Release-Pipeline prüft die EXE isoliert, bevor sie das ZIP veröffentlicht.
- **Aufnahmen:** Kommandozeile und Hintergrundaufnahme teilen die Ausschlussregeln für Apps, Fenstertitel und erkannte URLs sowie die Aufbereitung der Reader-Ergebnisse.
- **Hintergrundaufträge:** Beim Beenden nehmen Konvertierung und Transkription keine neuen Aufträge mehr an. Laufende und bereits angenommene Arbeit darf auslaufen; bei Zeitüberschreitung wird ein Abbruch angefordert.
- **Dateien und Einstellungen:** Tray-Einstellungen und OCR-Dialog schreiben die Konfiguration atomar und bewahren unbekannte JSON-Felder. YAML-Frontmatter erhält Windows-Pfade und mehrzeilige Inhalte.
- **Dokumentation:** Die README trennt den Start mit der fertigen Tray-App vom Build aus Quellcode und erklärt die Datenschutzoptionen.

[Änderungen seit v0.2.0](https://github.com/schirkan/ai-recall/compare/v0.2.0...v0.2.1)

## v0.2.0 – 2026-11-21

Umstieg auf .NET 10 und ein einzelnes Windows-x64-Binary; Korrekturen für Capture-Filter und -Stopp, Tray-Einstellungen, Teams-Polling sowie Audio-Stopp und WAV-Finalisierung. [GitHub-Release v0.2.0](https://github.com/schirkan/ai-recall/releases/tag/v0.2.0)
