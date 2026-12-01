using System.Reflection;
using System.Text.Json;

using AiRecall.AppReader.Base;
using AiRecall.AppReader.Browser;
using AiRecall.AppReader.Documents;
using AiRecall.AppReader.Notepad;
using AiRecall.AppReader.OneNote;
using AiRecall.AppReader.Outlook;
using AiRecall.AppReader.Pdf;
using AiRecall.AppReader.Teams;
using AiRecall.Core.Configuration;
using AiRecall.Core.Models;

using Serilog;

using Xunit;

namespace AiRecall.Core.Tests.AppReaders;

/// <summary>
/// Contract-Tests fuer die plugin-eigenen Settings (Spec 0020 §Plugin-Settings).
/// <para>
/// Kern-Aussagen:
/// <list type="bullet">
///   <item>Der Core definiert KEINE plugin-spezifischen Settings-Klassen.</item>
///   <item>Die Settings bleiben in EINER Config-Datei (appReader.&lt;key&gt;).</item>
///   <item>Die JSON-Keys bleiben stabil (Rueckwaertskompatibilitaet).</item>
///   <item>Der Bridge laedt/speichert die Plugin-Instanzen.</item>
/// </list>
/// </para>
/// </summary>
public class PluginSettingsContractTests
{
    private static ILogger Logger() => new LoggerConfiguration().CreateLogger();

    private static AppReaderRegistry Registry()
    {
        return AppReaderRegistry.FromReaders(
            new IAppReader[]
            {
                new OutlookAppReader(),
                new BrowserAppReader(),
                new NotepadAppReader(),
                new WordAppReader(),
                new PdfViewerAppReader(),
                new OneNoteAppReader(),
                new TeamsAppReader(),
            },
            Logger());
    }

    [Fact]
    public void Core_DefiniertKeinePluginSettingsKlassen()
    {
        // Der Core (AiRecall.Core) darf keine plugin-spezifischen Settings-
        // Klassen mehr enthalten — die liegen ausschliesslich in den Plugins.
        var coreTypes = typeof(AppConfig).Assembly.GetTypes()
            .Select(t => t.Name)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var forbidden in new[]
                 {
                     "TeamsConfig", "OneNoteConfig", "BrowserConfig", "OutlookConfig",
                     "NotepadConfig", "DocumentsConfig", "PdfConfig", "CdpConfig",
                     "MarkdownSettings", "HtmlToMarkdownOptions"
                 })
        {
            Assert.False(coreTypes.Contains(forbidden),
                $"'{forbidden}' darf nicht mehr im Core definiert sein (Spec 0020).");
        }
    }

    [Fact]
    public void PluginSettings_Keys_Stabil_Und_Bekannt()
    {
        var registry = Registry();
        var keys = registry.SettingsProviders.Select(p => p.SettingsKey).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Equal(7, keys.Count);
        foreach (var expected in new[] { "outlook", "browser", "notepad", "documents", "pdf", "onenote", "teams" })
        {
            Assert.Contains(expected, keys);
        }
    }

    [Fact]
    public void AppReaderConfig_LaedtUnbekannteSektionen_InDenBag()
    {
        // Bestehende Config-Dateien haben "appReader.teams" usw. — die Werte
        // landen im Bag, bleiben aber unter demselben JSON-Key erhalten.
        var json = """
        {
          "appReader": {
            "enabled": true,
            "pluginPath": ".",
            "teams": { "enabled": false, "maxContentKB": 111 },
            "unbekannt": { "a": 1 }
          }
        }
        """;

        var config = AiRecall.Trigger.ConfigSerializer.Deserialize(json);

        Assert.True(config.AppReader.Enabled);
        Assert.True(config.AppReader.PluginSettings.ContainsKey("teams"));
        Assert.True(config.AppReader.PluginSettings.ContainsKey("unbekannt"));
        var teams = config.AppReader.PluginSettings["teams"];
        Assert.False(teams.GetProperty("enabled").GetBoolean());
        Assert.Equal(111, teams.GetProperty("maxContentKB").GetInt32());
    }

    [Fact]
    public void Bridge_LaedtPluginSettings_InDiePluginInstanz()
    {
        var registry = Registry();
        var config = new AppConfig();
        config.AppReader.PluginSettings["teams"] = JsonSerializer.SerializeToElement(
            new TeamsConfig { Enabled = false, MaxContentKB = 321, PreferredStrategy = TeamsPreferredStrategy.Uia },
            ConfigJson.Options);

        AppReaderSettingsBridge.LoadIntoPlugins(registry, config, Logger());

        var teams = (TeamsConfig)registry.SettingsProviders
            .First(p => p.SettingsKey == "teams").SettingsInstance;
        Assert.False(teams.Enabled);
        Assert.Equal(321, teams.MaxContentKB);
        Assert.Equal(TeamsPreferredStrategy.Uia, teams.PreferredStrategy);
    }

    [Fact]
    public void Bridge_SchreibtPluginSettings_ZurueckInDieConfig()
    {
        var registry = Registry();
        var config = new AppConfig();

        var teams = (TeamsConfig)registry.SettingsProviders
            .First(p => p.SettingsKey == "teams").SettingsInstance;
        teams.MaxContentKB = 999;
        teams.PreferredStrategy = TeamsPreferredStrategy.Cdp;

        AppReaderSettingsBridge.SaveFromPlugins(registry, config, Logger());

        Assert.True(config.AppReader.PluginSettings.ContainsKey("teams"));
        var stored = config.AppReader.PluginSettings["teams"];
        Assert.Equal(999, stored.GetProperty("maxContentKB").GetInt32());
        Assert.Equal("cdp", stored.GetProperty("preferredStrategy").GetString());
    }

    [Fact]
    public void SaveAtomic_BehaeltPluginSektionUnterGleichemKey()
    {
        var path = Path.Combine(Path.GetTempPath(), "ai-recall-plugin-settings-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var config = new AppConfig();
            config.AppReader.PluginSettings["onenote"] = JsonSerializer.SerializeToElement(
                new OneNoteConfig { MaxContentKB = 77, HierarchyDepth = OneNoteHierarchyDepth.PageOnly },
                ConfigJson.Options);

            AiRecall.Trigger.ConfigSerializer.SaveAtomic(config, path);

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var onenote = doc.RootElement.GetProperty("appReader").GetProperty("onenote");
            Assert.Equal(77, onenote.GetProperty("maxContentKB").GetInt32());
            Assert.Equal("pageOnly", onenote.GetProperty("hierarchyDepth").GetString());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void EnumSettings_WerdenCaseInsensitiveGelesen()
    {
        // Bestands-Configs nutzen PascalCase ("PageAndSection"), neue Writes
        // nutzen camelCase ("pageAndSection") — beides muss lesbar sein.
        var legacy = JsonSerializer.Deserialize<OneNoteConfig>(
            """{ "hierarchyDepth": "PageAndSectionAndNotebook" }""", ConfigJson.Options)!;
        Assert.Equal(OneNoteHierarchyDepth.PageAndSectionAndNotebook, legacy.HierarchyDepth);

        var current = JsonSerializer.Deserialize<OneNoteConfig>(
            """{ "hierarchyDepth": "pageAndSection" }""", ConfigJson.Options)!;
        Assert.Equal(OneNoteHierarchyDepth.PageAndSection, current.HierarchyDepth);
    }

    [Fact]
    public void PluginSettings_DefaultConfigIstLesbar()
    {
        // Das ausgelieferte default-config.json nutzt die alten (PascalCase-)
        // Enum-Werte und muss weiterhin geladen werden.
        var json = """
        {
          "appReader": {
            "teams": { "preferredStrategy": "Auto", "autoRecordMeetings": true },
            "onenote": { "hierarchyDepth": "PageAndSection", "activePageStrategy": "WindowsApi" }
          }
        }
        """;

        var config = AiRecall.Trigger.ConfigSerializer.Deserialize(json);
        var registry = Registry();
        AppReaderSettingsBridge.LoadIntoPlugins(registry, config, Logger());

        var teams = (TeamsConfig)registry.SettingsProviders.First(p => p.SettingsKey == "teams").SettingsInstance;
        Assert.Equal(TeamsPreferredStrategy.Auto, teams.PreferredStrategy);
        Assert.True(teams.AutoRecordMeetings);

        var onenote = (OneNoteConfig)registry.SettingsProviders.First(p => p.SettingsKey == "onenote").SettingsInstance;
        Assert.Equal(OneNoteHierarchyDepth.PageAndSection, onenote.HierarchyDepth);
        Assert.Equal(OneNoteActivePageStrategy.WindowsApi, onenote.ActivePageStrategy);
    }
}
