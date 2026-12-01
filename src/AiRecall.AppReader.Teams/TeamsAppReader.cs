using System.Diagnostics;
using System.Text;
using System.Windows.Forms;
using AiRecall.AppReader.Base;
using AiRecall.Core.Configuration;
using AiRecall.Core.Models;
using AiRecall.Core.Persistence;
using Serilog;

namespace AiRecall.AppReader.Teams;

/// <summary>
/// Microsoft Teams App-Reader (Process <c>ms-teams</c>) — Modern Teams (Spec 0011).
///
/// <para>
/// Im Gegensatz zu Outlook (Dual-Mode mit OnPoll + Folder-Iteration) und
/// OneNote (Page-orientiert, Read only) ist Teams <b>Chat-orientiert</b>:
/// der User hat EIN aktives Chat-Tab. Es gibt keinen konstanter Stream
/// (anders als Outlook-Mails), aber auch keine einzelne Page (anders als
/// OneNote). Capture wird ausschliesslich ueber den Trigger (Foreground-Event)
/// ausgeloest.
/// </para>
///
/// <para>
/// Pipeline (siehe Spec 0011 §Active-Chat-Strategie):
/// </para>
/// <list type="number">
///   <item><see cref="TeamsCdpReader"/> (opt-in, CDP wenn verfuegbar)</item>
///   <item><see cref="TeamsUiaReader"/> (Standard, UIA-TextPattern)</item>
///   <item>Title-Fallback (nur Title + Hinweis-Body)</item>
/// </list>
///
/// <para>
/// Persistenz-Schema (zentral, Spec 0011): <c>capture/yyyy-MM-dd/{process}/{base}.content.md</c>.
/// Frontmatter und Attribut-Politik schreibt <c>CaptureWriter</c>.
/// </para>
/// </summary>
public sealed class TeamsAppReader : AppReaderBase<TeamsConfig>, IAppReaderSettingsPanelProvider, IMeetingPresenceSource
{
    /// <summary>Modern-Teams-Prozessname (case-insensitive fuer <see cref="AppReaderBase.MatchesProcess"/>).</summary>
    public const string TeamsProcessName = "ms-teams";


    private ILogger? _logger;

    /// <summary>Parameterloser Konstruktor (fuer <see cref="System.Activator.CreateInstance(Type)"/> im Plugin-Loader).</summary>
    public TeamsAppReader() { }

    /// <summary>
    /// Test-Konstruktor (internal, sichtbar fuer <c>AiRecall.Core.Tests</c>):
    /// injiziert Logger, sodass Tests ohne Serilog-Setup laufen koennen.
    /// </summary>
    internal TeamsAppReader(ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override IReadOnlyCollection<string> SupportedProcesses { get; } = new[] { TeamsProcessName };
    public override string DisplayName => "Microsoft Teams (UIA; CDP opt-in)";

    // ==========================================================================
    // IMeetingPresenceSource (Spec 0020) — Meeting-Anwesenheit fuer den Trigger
    // ==========================================================================

    /// <inheritdoc />
    bool IMeetingPresenceSource.Enabled => PluginSettings.Enabled;

    /// <inheritdoc />
    bool IMeetingPresenceSource.AutoRecordMeetings => PluginSettings.AutoRecordMeetings;

    /// <inheritdoc />
    int IMeetingPresenceSource.MinMeetingDurationSeconds => PluginSettings.MinMeetingDurationSeconds;

    /// <inheritdoc />
    int IMeetingPresenceSource.PresencePollIntervalSeconds => PluginSettings.PresencePollIntervalSeconds;

    /// <inheritdoc />
    public Task<MeetingPresenceSnapshot> GetSnapshotAsync(CancellationToken cancellationToken)
        => TeamsAppReader.TryGetActiveMeetingAsync(PluginSettings, _logger, cancellationToken);


    /// <inheritdoc />
    public override string SettingsKey => "teams";

    /// <inheritdoc />
    public override string SettingsDisplayName => "Teams";

    /// <inheritdoc />
    public Control CreateSettingsPanel(object settingsInstance)
        => SettingsPanelBuilder.Create(
            settingsInstance,
            SettingsDisplayName,
            "Meeting-Aufnahmen: 'autoRecordMeetings' startet die Aufnahme automatisch, " +
            "'presencePollIntervalSeconds' steuert, wie oft die Anwesenheit geprueft wird.");

    public override bool SupportsBackgroundPolling => false;

    // ============================================================================
    // Read: aktiver Teams-Chat
    // ============================================================================

    public override AppReaderResult? Read(WindowInfo window, AppReaderContext context)
    {
        var cfg = PluginSettings;
        _logger = context.Logger;

        if (!cfg.Enabled)
        {
            return null;
        }

        try
        {
            // 1) Title-Parsing als Common-Path: liefert Chat-Title, Chat-Type
            var titleInfo = TeamsUiaReader.ParseWindowTitle(window.Title);
            if (titleInfo.Kind == TeamsChatKind.Unknown && string.IsNullOrEmpty(titleInfo.FormattedTitle))
            {
                return null;
            }

            // 2) Strategy-Aufloesung
            var strategy = cfg.PreferredStrategy switch
            {
                TeamsPreferredStrategy.Cdp => "cdp",
                TeamsPreferredStrategy.Uia => "uia",
                _ => "auto",
            };
            var preferCdp = strategy != "uia" && cfg.UseCdpIfAvailable;
            var cdpOnly = strategy == "cdp";
            var uiaOnly = strategy == "uia";

            TeamsContent? captured = null;

            // 3) CDP-Pfad (async; Read ist sync — wir blockieren kurz)
            if (preferCdp || cdpOnly)
            {
                try
                {
                    captured = TryGetActiveChatCdp(cfg).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    context.Logger.Warning(ex, "TeamsAppReader: CDP-Pfad failed");
                }
            }

            // 4) UIA-Pfad (Standard-Fallback, sync)
            if (captured == null && !cdpOnly)
            {
                if (TeamsUiaReader.IsTeamsChatWindow(window.Handle))
                {
                    captured = TeamsUiaReader.TryGetActiveChat(window.Handle, cfg.MaxContentKB);
                }
            }

            // 5) Title-Fallback (wenn weder CDP noch UIA Content liefern)
            if (captured == null)
            {
                captured = BuildTitleFallbackContent(titleInfo);
            }

            // 6) SkipChatPatterns-Filter
            foreach (var pattern in cfg.SkipChatPatterns)
            {
                if (string.IsNullOrEmpty(pattern)) continue;
                if (titleInfo.FormattedTitle.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    context.Logger.Information(
                        "TeamsAppReader: skipping chat (title '{Title}' matches skip-pattern '{Pattern}')",
                        titleInfo.FormattedTitle, pattern);
                    return null;
                }
            }

            // 7) IncludeSenderPatterns-Filter (Whitelist, leer = alle)
            var senderSet = captured.SenderSet;
            var senderList = senderSet.Count == 0
                ? Array.Empty<string>()
                : FilterAndSortSenders(senderSet, cfg.IncludeSenderPatterns).ToArray();

            // 8) Hierarchy + Chat-ID deterministisch aus Title|Type|SenderSet
            var chatId = TeamsHierarchyInfo.ComputeChatId(
                titleInfo.FormattedTitle,
                titleInfo.ChatTypeLabel,
                senderSet);
            var hierarchy = new TeamsHierarchyInfo(
                ChatTitle: titleInfo.FormattedTitle,
                ChatType: titleInfo.ChatTypeLabel,
                ChatId: chatId,
                IsMeeting: titleInfo.IsMeeting);

            // 9) Markdown-Composition
            var md = BuildFullMarkdown(hierarchy, captured!.BodyMarkdown);

            // 10) AppReaderResult — Identifier und Review-Infos. Das
            //     YAML-Frontmatter schreibt zentral CaptureWriter.
            var extra = new Dictionary<string, string>
            {
                ["chatId"] = chatId,
                ["chatTitle"] = titleInfo.FormattedTitle,
                ["chatType"] = titleInfo.ChatTypeLabel,
                ["isMeeting"] = titleInfo.IsMeeting ? "true" : "false",
            };
            if (senderList.Length > 0)
            {
                extra["senders"] = string.Join(", ", senderList);
            }

            return new AppReaderResult(
                ContentMarkdown: md,
                ContextLabel: string.IsNullOrWhiteSpace(titleInfo.FormattedTitle)
                    ? hierarchy.ChatIdShort
                    : titleInfo.FormattedTitle,
                ContextKind: "teams-chat",
                ReaderName: DisplayName,
                ReaderVersion: typeof(TeamsAppReader).Assembly.GetName().Version?.ToString() ?? "0.0.0",
                Extra: extra);
        }
        catch (Exception ex)
        {
            context.Logger.Warning(ex, "TeamsAppReader: Read failed for HWND 0x{Hwnd:X}", window.Handle.ToInt64());
            return null;
        }
    }

    // ============================================================================
    // Process-Detection (statisch)
    // ============================================================================

    /// <summary>
    /// Liefert <c>true</c>, wenn ein Modern-Teams-Prozess laeuft. Nuetzlich fuer
    /// UI-Hinweise (TrayApp) und Diagnostics.
    /// </summary>
    public static bool IsTeamsProcessRunning()
    {
        try
        {
            return Process.GetProcessesByName(TeamsProcessName).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// ChatId-Short (8 Zeichen) aus Eingabe (Chat-Title oder Hierarchy).
    /// Oeffentlich fuer Test-Fixtures und Debugging.
    /// </summary>
    public static string ShortId(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "0";
        var clean = input.Replace("-", string.Empty).Replace(" ", string.Empty);
        return clean.Length <= 8 ? clean : clean.Substring(0, 8);
    }

    // ============================================================================
    // Helper-Pfad: CDP-Async-bridge (Read ist sync, CDP ist async)
    // ============================================================================

    private async Task<TeamsContent?> TryGetActiveChatCdp(TeamsConfig cfg)
    {
        var reachable = await TeamsCdpReader.TryFindEndpointAsync(cfg.CdpEndpoint, cfg.CdpTimeoutMs).ConfigureAwait(false);
        if (!reachable) return null;

        return await TeamsCdpReader.TryGetActiveChatAsync(cfg.CdpEndpoint, cfg.CdpTimeoutMs).ConfigureAwait(false);
    }

    // ============================================================================
    // Title-Fallback-Pfad
    // ============================================================================

    private static TeamsContent BuildTitleFallbackContent(TeamsTitleInfo titleInfo)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Teams — {titleInfo.ChatTypeLabel}");
        sb.AppendLine();
        sb.AppendLine("*UIA und CDP-Pfad nicht verfuegbar — nur Title-Fallback.*  ");
        sb.AppendLine();
        sb.AppendLine($"**Chat-Title:** {titleInfo.FormattedTitle}  ");
        sb.AppendLine($"**Chat-Type:** {titleInfo.ChatTypeLabel}  ");
        if (titleInfo.IsMeeting)
        {
            sb.AppendLine("**Hinweis:** Meeting-Chat erkannt, Content via UIA/CDP nicht extrahiert.  ");
        }
        return new TeamsContent(
            BodyMarkdown: sb.ToString(),
            SenderSet: Array.Empty<string>(),
            Source: "teams-title-fallback");
    }

    // ============================================================================
    // Sender-Whitelist-Filter
    // ============================================================================

    private static IEnumerable<string> FilterAndSortSenders(
        IReadOnlyCollection<string> senders,
        IReadOnlyCollection<string> includePatterns)
    {
        if (includePatterns.Count == 0) return senders.OrderBy(s => s, StringComparer.OrdinalIgnoreCase);

        var filtered = new List<string>();
        foreach (var s in senders)
        {
            foreach (var pattern in includePatterns)
            {
                if (string.IsNullOrEmpty(pattern)) continue;
                if (s.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                {
                    filtered.Add(s);
                    break;
                }
            }
        }
        return filtered.OrderBy(s => s, StringComparer.OrdinalIgnoreCase);
    }

    // ============================================================================
    // Markdown-Composition (Full-Pattern mit Frontmatter)
    // ============================================================================

    internal string BuildFullMarkdown(
        TeamsHierarchyInfo hierarchy,
        string bodyMd)
    {
        var sb = new StringBuilder();

        // Header — das YAML-Frontmatter schreibt zentral CaptureWriter.
        sb.AppendLine($"# {hierarchy.ChatTitle}");
        sb.AppendLine();
        sb.AppendLine($"*Chat-Type: {hierarchy.ChatType}*  ");
        if (hierarchy.IsMeeting)
        {
            sb.AppendLine("*Hinweis: Meeting-Chat erkannt.*  ");
        }
        sb.AppendLine();

        // Body
        if (string.IsNullOrWhiteSpace(bodyMd))
        {
            sb.AppendLine("_(empty chat)_");
        }
        else
        {
            sb.AppendLine(bodyMd);
        }
        return sb.ToString();
    }

    // ============================================================================
    // Meeting-Presence (Spec 0013 v0.3 §1) — Polling-API fuer MeetingPresencePoller
    // ============================================================================

    /// <summary>
    /// Liefert einen Snapshot der aktuellen Teams-Meeting-Anwesenheit.
    /// Polling-API fuer <c>MeetingPresencePoller</c> (Spec 0013 v0.3 §1):
    /// iteriert alle laufenden <c>ms-teams</c>-Prozesse und prueft, ob ein
    /// MainWindow mit Title-Prefix <c>"Meeting |"</c> existiert.
    /// </summary>
    /// <remarks>
    /// Polling-Strategie:
    /// <list type="number">
    ///   <item><see cref="Process.GetProcessesByName(string)"/> fuer alle ms-teams-Prozesse.</item>
    ///   <item>Pro Prozess: <see cref="Process.MainWindowTitle"/> parsen via
    ///         <see cref="TeamsUiaReader.ParseWindowTitle"/>.</item>
    ///   <item>Pruefen auf <see cref="TeamsChatKind.Meeting"/> (= Title-Prefix "Meeting |").</item>
    ///   <item>Bei Fund: Snapshot mit Topic, WindowTitle, ChatIdShort zurueckgeben.</item>
    ///   <item>Sonst: Snapshot mit <c>IsActive=false</c>.</item>
    /// </list>
    /// 3-Strategy-Aufloesung (CDP/UIA) wird hier <b>nicht</b> angewendet — fuer
    /// Presence brauchen wir nur Title, nicht Content. CDP/UIA wird im <see cref="Read"/>-Pfad
    /// fuer die Capture-Extraktion genutzt.
    /// </remarks>
    public static Task<MeetingPresenceSnapshot> TryGetActiveMeetingAsync(
        TeamsConfig cfg,
        Serilog.ILogger? logger,
        CancellationToken ct)
    {
        if (!cfg.Enabled)
        {
            return Task.FromResult(new MeetingPresenceSnapshot(IsActive: false, Topic: null, WindowTitle: null, ChatIdShort: null));
        }

        try
        {
            var processes = Process.GetProcessesByName(TeamsProcessName);
            try
            {
                foreach (var proc in processes)
                {
                    ct.ThrowIfCancellationRequested();

                    var title = proc.MainWindowTitle;
                    if (string.IsNullOrEmpty(title)) continue;

                    var titleInfo = TeamsUiaReader.ParseWindowTitle(title);
                    if (titleInfo.Kind != TeamsChatKind.Meeting) continue;

                    // Meeting gefunden.
                    var topic = ExtractMeetingTopic(title);
                    var chatId = TeamsHierarchyInfo.ComputeChatId(
                        titleInfo.FormattedTitle,
                        titleInfo.ChatTypeLabel,
                        Array.Empty<string>());
                    var chatIdShort = ShortId(chatId);

                    logger?.Debug("TeamsAppReader.TryGetActiveMeetingAsync: meeting detected: {Title} -> topic='{Topic}', chatIdShort={ChatIdShort}",
                        title, topic, chatIdShort);

                    return Task.FromResult(new MeetingPresenceSnapshot(
                        IsActive: true,
                        Topic: topic,
                        WindowTitle: title,
                        ChatIdShort: chatIdShort));
                }
            }
            finally
            {
                foreach (var proc in processes) proc.Dispose();
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.Warning(ex, "TeamsAppReader.TryGetActiveMeetingAsync: failed");
        }

        return Task.FromResult(new MeetingPresenceSnapshot(IsActive: false, Topic: null, WindowTitle: null, ChatIdShort: null));
    }

    /// <summary>
    /// Extrahiert den Topic-Namen aus einem Teams-Meeting-Title.
    /// Format: <c>"Meeting | &lt;Topic&gt; - Microsoft Teams"</c> → <c>"&lt;Topic&gt;"</c>.
    /// Gibt <c>null</c> zurueck, wenn das Format nicht erkannt wird.
    /// </summary>
    private static string? ExtractMeetingTopic(string windowTitle)
    {
        if (string.IsNullOrEmpty(windowTitle)) return null;

        const string prefix = "Meeting | ";
        const string suffix = " - Microsoft Teams";

        var startIdx = windowTitle.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (startIdx < 0) return null;
        startIdx += prefix.Length;

        // Suffix kann mehrfach vorkommen (selten, aber moeglich) — wir nehmen den letzten
        var endIdx = windowTitle.LastIndexOf(suffix, StringComparison.OrdinalIgnoreCase);
        if (endIdx < 0 || endIdx <= startIdx)
        {
            // Kein Suffix gefunden — nimm alles nach dem Prefix
            return windowTitle[startIdx..].Trim();
        }

        return windowTitle[startIdx..endIdx].Trim();
    }
}
