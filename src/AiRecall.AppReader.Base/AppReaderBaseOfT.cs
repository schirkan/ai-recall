using System.Text.Json.Nodes;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Basisklasse fuer Reader mit eigenen Settings (Spec 0020 §Plugin-Settings).
/// <para>
/// Der generische Parameter ist die plugin-eigene Settings-Klasse — sie liegt
/// im Plugin, der Core kennt sie nicht. Der Reader besitzt die lebende
/// Instanz und meldet sie ueber <see cref="IAppReader.Settings"/> an.
/// </para>
/// </summary>
/// <typeparam name="TConfig">Plugin-eigene Settings-Klasse (POCO).</typeparam>
public abstract class AppReaderBase<TConfig> : AppReaderBase, IAppReaderSettingsProvider
    where TConfig : class, new()
{
    /// <summary>Die lebende Settings-Instanz des Plugins.</summary>
    public TConfig PluginSettings { get; } = new();

    /// <summary>JSON-Key unterhalb von <c>"appReader"</c>, z. B. <c>"teams"</c>.</summary>
    public abstract string SettingsKey { get; }

    /// <summary>Anzeigename der Sektion im Settings-Dialog, z. B. <c>"Teams"</c>.</summary>
    public abstract string SettingsDisplayName { get; }

    /// <summary>Typ der plugin-eigenen Settings-Klasse.</summary>
    public Type SettingsType => typeof(TConfig);

    object IAppReaderSettingsProvider.SettingsInstance => PluginSettings;

    public override IAppReaderSettingsProvider? Settings => this;

    /// <inheritdoc />
    public void LoadSettings(JsonNode? node) => AppReaderSettings.LoadInto(PluginSettings, node);

    /// <inheritdoc />
    public JsonNode SaveSettings() => AppReaderSettings.Save(PluginSettings);
}
