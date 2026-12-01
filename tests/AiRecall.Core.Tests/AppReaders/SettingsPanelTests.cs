using AiRecall.AppReader.Base;
using AiRecall.AppReader.Teams;
using AiRecall.Core.Configuration;

using Xunit;

namespace AiRecall.Core.Tests.AppReaders;

/// <summary>
/// Tests fuer das generische Settings-Formular (Spec 0020 §Plugin-UI).
/// </summary>
public class SettingsPanelTests
{
    [Fact]
    public void TextProperty_LaesstSichBearbeiten_UndWirdZurueckgeschrieben()
    {
        var cfg = new CaptureConfig { RootPath = "capture" };
        using var panel = new SettingsPanel(cfg, "Capture");

        var text = panel.Controls.OfType<TextBox>().First();
        Assert.Equal("capture", text.Text);

        text.Text = "anders";
        panel.ApplyEdits();

        Assert.Equal("anders", cfg.RootPath);
    }

    [Fact]
    public void BoolProperty_WirdAlsCheckBoxDargestellt()
    {
        var cfg = new TeamsConfig { Enabled = false };
        using var panel = new SettingsPanel(cfg, "Teams");

        var check = panel.Controls.OfType<CheckBox>().First();
        Assert.False(check.Checked);

        check.Checked = true;
        panel.ApplyEdits();

        Assert.True(cfg.Enabled);
    }

    [Fact]
    public void EnumProperty_WirdAlsAuswahllisteDargestellt()
    {
        var cfg = new TeamsConfig { PreferredStrategy = TeamsPreferredStrategy.Uia };
        using var panel = new SettingsPanel(cfg, "Teams");

        var combo = panel.Controls.OfType<ComboBox>().First();
        Assert.Equal("Uia", combo.SelectedItem);
        Assert.Contains("Auto", combo.Items.Cast<object>().Select(i => i.ToString()));

        combo.SelectedItem = "Auto";
        panel.ApplyEdits();

        Assert.Equal(TeamsPreferredStrategy.Auto, cfg.PreferredStrategy);
    }

    [Fact]
    public void ListenProperty_WirdAlsTextfeldDargestellt()
    {
        var cfg = new TeamsConfig { SkipChatPatterns = { "Meeting" } };
        using var panel = new SettingsPanel(cfg, "Teams");

        var list = panel.Controls.OfType<TextBox>()
            .First(t => t.Text.Contains("Meeting"));
        Assert.Contains("Meeting", list.Text);

        list.Text = "Meeting, Status Bot";
        panel.ApplyEdits();

        Assert.Equal(new[] { "Meeting", "Status Bot" }, cfg.SkipChatPatterns);
    }

    [Fact]
    public void Panel_RechnetDieEditorSpalteBeiResizeNeu()
    {
        var cfg = new CaptureConfig();
        using var panel = new SettingsPanel(cfg, "Capture");
        panel.Size = new Size(800, 500);

        var text = panel.Controls.OfType<TextBox>().First();
        Assert.True(text.Width >= 240, "Editor muss mindestens die Mindestbreite haben.");
        Assert.True(text.Left + text.Width <= panel.ClientSize.Width,
            "Editor darf nicht ueber den Panel-Rand hinauslaufen.");
    }
}
