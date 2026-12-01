using System.Text.Json.Nodes;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Plugin-eigene Settings (Spec 0020 §Plugin-Settings).
/// <para>
/// Der Core kennt die konkreten Settings-Klassen NICHT. Sie werden ausschliesslich
/// im Plugin definiert; das Plugin liefert hier seine eigene Instanz plus die
/// JSON-Keys, unter denen sie in <c>config.json</c> unterhalb von
/// <c>appReader</c> persistiert werden.
/// </para>
/// <para>
/// Ein Plugin ohne eigene Settings implementiert dieses Interface nicht
/// (<see cref="IAppReader.Settings"/> bleibt dann <c>null</c>).
/// </para>
/// </summary>
public interface IAppReaderSettingsProvider
{
    /// <summary>
    /// JSON-Schluessel unterhalb von <c>"appReader"</c>, z. B. <c>"teams"</c>.
    /// Der Key muss stabil bleiben, damit bestehende Config-Dateien weiterhin
    /// geladen werden.
    /// </summary>
    string SettingsKey { get; }

    /// <summary>Anzeigename der Sektion im Settings-Dialog, z. B. <c>"Teams"</c>.</summary>
    string SettingsDisplayName { get; }

    /// <summary>
    /// Typ der Settings-Klasse (plugin-eigen). Wird fuer Clone/Deep-Copy und
    /// fuer die generische Schema-Anzeige verwendet.
    /// </summary>
    Type SettingsType { get; }

    /// <summary>Die lebende Settings-Instanz des Plugins (wird vom Plugin selbst benutzt).</summary>
    object SettingsInstance { get; }

    /// <summary>
    /// Laedt den eigenen Teilbaum aus der Config in die lebende Instanz.
    /// <paramref name="node"/> ist <c>null</c>, wenn kein Teilbaum vorliegt —
    /// dann bleiben (bzw. werden) die Defaults verwendet.
    /// </summary>
    void LoadSettings(JsonNode? node);

    /// <summary>
    /// Serialisiert den eigenen Teilbaum zur Persistierung. Das Ergebnis wird
    /// unter <see cref="SettingsKey"/> in <c>appReader</c> geschrieben.
    /// </summary>
    JsonNode SaveSettings();
}
