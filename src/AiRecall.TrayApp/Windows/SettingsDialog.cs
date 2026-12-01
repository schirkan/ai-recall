using System.Text.Json;

using AiRecall.AppReader.Base;
using AiRecall.Core.Configuration;
using AiRecall.Trigger;
using Serilog;

namespace AiRecall.TrayApp.Windows;

/// <summary>
/// Modal settings editor window (Spec 0009, Spec 0020). TreeView auf der linken Seite
/// mit allen Config-Sektionen (Top-Level + Sub-Sections). Rechte Seite:
/// das Settings-Formular der jeweiligen Sektion.
/// <para>
/// Core-Sektionen (Capture, Audio, Transcription, Trigger, …) werden generisch
/// ueber <see cref="SettingsPanelBuilder"/> gerendert. Plugin-Sektionen (Teams,
/// Outlook, …) liefert das Plugin selbst — ueber
/// <see cref="IAppReaderSettingsPanelProvider"/> oder, falls das Plugin keine
/// eigene UI mitbringt, ebenfalls generisch.
/// </para>
/// <para>
/// Save: Plugin-Settings zurueckschreiben, <see cref="ConfigSerializer.SaveAtomic"/>
/// (eine einzige User-Config-Datei) + Hot-Reload-Callback. Cancel verwirft die
/// im Dialog gemachten Aenderungen. Reload verwirft und laedt aus Disk.
/// </para>
/// </summary>
public sealed class SettingsDialog : Form
{
    private readonly AppConfig _originalConfig;
    private AppConfig _workingConfig;
    private readonly Action<AppConfig>? _onSave;
    private readonly AppReaderRegistry? _registry;
    private readonly SplitContainer _split;
    private readonly TreeView _tree;
    private readonly Panel _editorPanel;
    private readonly ToolStripStatusLabel _statusLabel;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;
    private readonly Button _reloadButton;
    private ConfigSectionDescriptor? _activeSection;
    private SettingsPanel? _activePanel;
    private IAppReaderSettingsProvider? _activeProvider;
    private object? _activePluginWorkingCopy;

    public SettingsDialog(
        AppConfig config,
        Action<AppConfig>? onSave = null,
        AppReaderRegistry? registry = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        _originalConfig = config;
        _workingConfig = DeepClone(config);
        _onSave = onSave;
        _registry = registry;

        Text = "AiRecall — Settings";
        Width = 900;
        Height = 650;
        // Bug-Bash 2026-07-06 I-UE: Dialog erscheint unten rechts am Bildschirm-
        // rand mit 20 px Padding (statt zentriert ueber Parent). Funktioniert auch
        // ohne sichtbares Parent (TrayApp). Form-Groesse wird in OnShown auf
        // WorkingArea begrenzt, damit das Fenster bei kleinen Bildschirmen nicht
        // ueber den Rand hinausragt.
        StartPosition = FormStartPosition.Manual;
        WindowPlacement.PositionBottomRight(this, padding: 20);
        MinimizeBox = false;
        MaximizeBox = true;
        FormBorderStyle = FormBorderStyle.Sizable;
        ShowInTaskbar = false;

        // SplitContainer: links TreeView, rechts Editor-Panel.
        // Bug-Bash 2026-07-06 I-16: SplitterDistance als fixer Pixelwert war
        // zu breit fuer die TreeView (die Section-Namen sind oft nur 4-12
        // Zeichen). Stattdessen FixedPanel=Panel1 setzen, dann berechnet
        // WinForms die Breite selbst, und die TreeView bekommt exakt den
        // Platz, den sie braucht. Der Rest geht an Panel2 (Editor-Panel).
        _split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            // Panel1MinSize als Sicherheitsnetz: TreeView braucht min. ~140 px
            // fuer die laengsten Section-Namen wie "screenRecorder".
            Panel1MinSize = 140,
            // SplitterWidth etwas geraumiger fuers Dragging
            SplitterWidth = 6,
            // Initialer Wert wird in OnShown an aktuelle Form-Groesse angepasst.
            SplitterDistance = 200
        };
        Controls.Add(_split);

        _tree = new TreeView
        {
            Dock = DockStyle.Fill,
            HideSelection = false
        };
        _tree.AfterSelect += OnTreeNodeSelected;
        _split.Panel1.Controls.Add(_tree);

        _editorPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12)
        };
        _split.Panel2.Controls.Add(_editorPanel);

        // Bug-Bash 2026-07-06 I-19: StatusBar + Buttons liegen jetzt im
        // split.Panel2 (docked Bottom), nicht mehr im Form selbst. Vorher
        // ueberlappte das Button-Panel (Dock=Bottom, z-order-top) den
        // Resize-Handle unten-rechts. Im SplitContainer ist der Resize-
        // Grip des Forms jetzt unter dem Panel1, nicht unter den Buttons.
        _statusLabel = new ToolStripStatusLabel();
        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_statusLabel);
        _split.Panel2.Controls.Add(statusStrip);
        statusStrip.Dock = DockStyle.Bottom;

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 36,
            Padding = new Padding(4)
        };
        _saveButton = new Button { Text = "💾 Save", Width = 100, Height = 28 };
        _saveButton.Click += OnSaveClicked;
        _cancelButton = new Button { Text = "✖ Cancel", Width = 100, Height = 28 };
        _cancelButton.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        _reloadButton = new Button { Text = "↻ Reload", Width = 100, Height = 28 };
        _reloadButton.Click += (_, _) => ReloadFromDisk();
        buttonPanel.Controls.AddRange(new Control[] { _saveButton, _cancelButton, _reloadButton });
        _split.Panel2.Controls.Add(buttonPanel);

        // TreeView füllen
        PopulateTree();
        if (_tree.Nodes.Count > 0) _tree.SelectedNode = _tree.Nodes[0];

        UpdateStatus();
    }

    private void PopulateTree()
    {
        _tree.Nodes.Clear();
        _activeSection = null;
        _activePanel = null;
        _activeProvider = null;
        _activePluginWorkingCopy = null;

        // Registry liefert die Plugin-Sektionen — der Core kennt die
        // plugin-spezifischen Settings-Klassen nicht (Spec 0020).
        var sections = ConfigSchemaReflection.GetTopLevelSections(_workingConfig, _registry);
        foreach (var section in sections)
        {
            var node = BuildTreeNode(section);
            _tree.Nodes.Add(node);
        }
        _tree.ExpandAll();
    }

    /// <summary>
    /// Bug-Bash 2026-07-06 I-18: Rekursiver Tree-Node-Aufbau. Vorher wurden
    /// Sub-Sub-Configs (browser.cdp, trigger.winEvents, …) als
    /// eigenstaendige Top-Level-Knoten behandelt, was zu einer flachen
    /// Liste mit 15+ Knoten fuehrte. Jetzt: echte Baumstruktur.
    /// </summary>
    private static TreeNode BuildTreeNode(ConfigSectionDescriptor section)
    {
        var node = new TreeNode(section.DisplayName) { Tag = section };
        foreach (var sub in section.SubSections)
        {
            node.Nodes.Add(BuildTreeNode(sub));
        }
        return node;
    }

    private void OnTreeNodeSelected(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is not ConfigSectionDescriptor section) return;

        // Erst Edits der VORHER sichtbaren Sektion uebernehmen, damit sie
        // bei Save nicht verloren gehen.
        if (_activeSection is not null && !ReferenceEquals(_activeSection, section))
        {
            ApplyActiveSection();
        }
        _activeSection = section;
        RenderSection(section);
    }

    /// <summary>
    /// Rendert die Sektion: Plugin-Sektionen ueber die plugin-eigene UI,
    /// Core-Sektionen generisch.
    /// </summary>
    private void RenderSection(ConfigSectionDescriptor section)
    {
        _editorPanel.Controls.Clear();
        _activePanel = null;
        _activeProvider = null;
        _activePluginWorkingCopy = null;

        var provider = FindPluginProvider(section);
        Control panel;

        if (provider is not null)
        {
            // Arbeitskopie: Cancel verwirft die Aenderungen, Save schreibt
            // sie in die lebende Plugin-Instanz zurueck.
            var workingCopy = AppReaderSettings.CloneInstance(provider.SettingsInstance);
            _activePluginWorkingCopy = workingCopy;
            _activeProvider = provider;

            panel = provider is IAppReaderSettingsPanelProvider uiProvider
                ? uiProvider.CreateSettingsPanel(workingCopy)
                : SettingsPanelBuilder.Create(workingCopy, provider.SettingsDisplayName);
        }
        else
        {
            panel = SettingsPanelBuilder.Create(section.Instance, section.DisplayName);
        }

        panel.Dock = DockStyle.Fill;
        _editorPanel.Controls.Add(panel);
        if (panel is SettingsPanel generic) _activePanel = generic;
    }

    /// <summary>
    /// Findet den Plugin-Provider zu einer Section. Plugin-Sektionen liegen
    /// unter "appReader.&lt;key&gt;"; der Key kommt vom Plugin (Spec 0020).
    /// </summary>
    private IAppReaderSettingsProvider? FindPluginProvider(ConfigSectionDescriptor section)
    {
        if (_registry is null) return null;
        if (!section.Path.StartsWith("appReader.", StringComparison.OrdinalIgnoreCase)) return null;

        var key = section.Path["appReader.".Length..];
        return _registry.SettingsProviders
            .FirstOrDefault(p => string.Equals(p.SettingsKey, key, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Uebernimmt die Edits der aktuell sichtbaren Sektion.
    /// Plugin-Sektionen: Arbeitskopie zurueck in die Plugin-Instanz schreiben.
    /// Core-Sektionen: generisches Panel wendet die Edits an.
    /// </summary>
    private void ApplyActiveSection()
    {
        if (_activeProvider is not null)
        {
            if (_activePluginWorkingCopy is null) return;
            try
            {
                var node = JsonSerializer.SerializeToNode(_activePluginWorkingCopy, ConfigJson.Options);
                _activeProvider.LoadSettings(node);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "SettingsDialog: could not apply plugin settings for {Key}",
                    _activeProvider.SettingsKey);
            }
            return;
        }

        _activePanel?.ApplyEdits((prop, ex) =>
            Log.Warning(ex, "Could not parse value for property {Property}", prop));
    }

    /// <summary>
    /// Beim ersten Anzeigen den Splitter proportional setzen (~30% fuer
    /// TreeView, Rest fuer Editor). FixedPanel=Panel1 sorgt dafuer, dass
    /// der User die TreeView-Groesse nicht versehentlich auf null druecken
    /// kann.
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Bug-Bash 2026-07-06 I-UE: Position nach OnShown erneut anwenden
        // (Form.Size kann sich durch AutoSize/Resize noch geaendert haben).
        WindowPlacement.OnShown(this);
        // Splitter proportional an aktuelle Client-Groesse anpassen.
        // Bug-Bash 2026-07-06 I-19: split ist jetzt direkt im Feld, nicht
        // mehr im Form.Controls (Button-Panel ist in Panel2 verschoben).
        int desired = Math.Max(_split.Panel1MinSize, (int)(_split.ClientSize.Width * 0.30));
        if (desired < _split.ClientSize.Width - 100)
        {
            _split.SplitterDistance = desired;
        }
    }

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            // Edits der aktuell sichtbaren Sektion uebernehmen (andere Sections
            // wurden bereits beim TreeView-Wechsel in OnTreeNodeSelected uebernommen).
            ApplyActiveSection();

            // Plugin-Settings in die Config uebernehmen: die Datei bleibt
            // zentral (eine User-Config), die Teilbaeume kommen von den Plugins.
            if (_registry is not null)
            {
                AppReaderSettingsBridge.SaveFromPlugins(_registry, _workingConfig, Log.Logger);
            }

            // Save atomic to user-config path
            var userPath = UserConfigLocator.GetUserConfigPath();
            ConfigSerializer.SaveAtomic(_workingConfig, userPath);
            Log.Information("SettingsDialog: saved config to {Path}", userPath);

            // Hot-reload via callback
            _onSave?.Invoke(_workingConfig);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "SettingsDialog: save failed");
            MessageBox.Show(this, $"Save failed: {ex.Message}", "AiRecall", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ReloadFromDisk()
    {
        var fresh = UserConfigLocator.LoadOrDefault(msg => Log.Warning("Config: {Msg}", msg));
        // Arbeits-Konfiguration komplett ersetzen (alle Sektionen, inkl.
        // Audio/Transcription/App — die CopyInto-Helferliste war unvollstaendig).
        _workingConfig = fresh;
        // Plugin-Instanzen ebenfalls neu laden.
        if (_registry is not null)
        {
            AppReaderSettingsBridge.LoadIntoPlugins(_registry, fresh, Log.Logger);
        }
        PopulateTree();
        if (_tree.Nodes.Count > 0) _tree.SelectedNode = _tree.Nodes[0];
        UpdateStatus();
    }

    private static AppConfig DeepClone(AppConfig src)
    {
        var json = ConfigSerializer.Serialize(src);
        return ConfigSerializer.Deserialize(json);
    }

    private void UpdateStatus()
    {
        _statusLabel.Text = $"Config: {UserConfigLocator.GetUserConfigPath()} | Apply: Save triggers hot-reload";
    }
}
