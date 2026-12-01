namespace AiRecall.AppReader.Base;

/// <summary>
/// Meeting-Anwesenheits-Quelle (Spec 0020).
/// <para>
/// Plattform-Contract, den ein Meeting-Plugin (z. B. Teams) implementiert.
/// Der Trigger kennt dadurch keine plugin-spezifischen Klassen mehr, sondern
/// nur diesen Vertrag. Die Quelle liefert Anwesenheits-Snapshots und die
/// zugehoerigen Aufnahme-Parameter.
/// </para>
/// </summary>
public interface IMeetingPresenceSource
{
    /// <summary>Ist die Anwesenheits-Erkennung aktiv (Plugin-Master-Switch)?</summary>
    bool Enabled { get; }

    /// <summary>Soll bei erkanntem Meeting automatisch eine Aufnahme starten?</summary>
    bool AutoRecordMeetings { get; }

    /// <summary>Mindestdauer eines Meetings in Sekunden (Debounce).</summary>
    int MinMeetingDurationSeconds { get; }

    /// <summary>Polling-Intervall in Sekunden.</summary>
    int PresencePollIntervalSeconds { get; }

    /// <summary>Liefert den aktuellen Anwesenheits-Snapshot.</summary>
    Task<MeetingPresenceSnapshot> GetSnapshotAsync(CancellationToken cancellationToken);
}
