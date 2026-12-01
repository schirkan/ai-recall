using System.Text.Json;
using System.Text.Json.Nodes;

using AiRecall.Core.Configuration;

using Serilog;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Bruecke zwischen der zentralen <c>config.json</c> und den plugin-eigenen
/// Settings-Instanzen (Spec 0020 §Persistenz).
/// <para>
/// Der Core kennt keine plugin-spezifischen Settings-Klassen: die Plugins
/// uebergeben ihre Instanzen ueber <see cref="IAppReaderSettingsProvider"/>.
/// Der Teilbaum liegt weiterhin zentral in <c>config.json</c> unterhalb von
/// <c>appReader.&lt;key&gt;</c> — es bleibt bei EINER User-Config-Datei.
/// </para>
/// </summary>
public static class AppReaderSettingsBridge
{
    /// <summary>
    /// Laedt die Plugin-Settings aus <paramref name="config"/> in die lebenden
    /// Plugin-Instanzen. Plugins ohne eigene Settings werden ignoriert.
    /// </summary>
    public static void LoadIntoPlugins(AppReaderRegistry registry, AppConfig config, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(config);

        foreach (var provider in registry.SettingsProviders)
        {
            try
            {
                JsonNode? node = null;
                if (config.AppReader.PluginSettings.TryGetValue(provider.SettingsKey, out var element))
                {
                    node = JsonNode.Parse(element.GetRawText());
                }

                provider.LoadSettings(node);
                logger?.Debug("AppReader settings loaded for {Key} ({Display})",
                    provider.SettingsKey, provider.SettingsDisplayName);
            }
            catch (Exception ex)
            {
                logger?.Warning(ex, "Failed to load AppReader settings for {Key}", provider.SettingsKey);
            }
        }
    }

    /// <summary>
    /// Schreibt die aktuellen Plugin-Settings zurueck in <paramref name="config"/>,
    /// damit sie beim Speichern der Config persistiert werden.
    /// </summary>
    public static void SaveFromPlugins(AppReaderRegistry registry, AppConfig config, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(config);

        foreach (var provider in registry.SettingsProviders)
        {
            try
            {
                var node = provider.SaveSettings();
                config.AppReader.PluginSettings[provider.SettingsKey] =
                    JsonSerializer.Deserialize<JsonElement>(node.ToJsonString(ConfigJson.Options));
                logger?.Debug("AppReader settings saved for {Key}", provider.SettingsKey);
            }
            catch (Exception ex)
            {
                logger?.Warning(ex, "Failed to save AppReader settings for {Key}", provider.SettingsKey);
            }
        }
    }
}
