namespace AiRecall.AppReader.Base;

/// <summary>
/// Optional: das Plugin liefert seine eigene Settings-UI (Spec 0020 §Plugin-UI).
/// <para>
/// Der Core baut fuer Core-Sektionen (Audio, Transcription, Trigger, …) ein
/// generisches Formular. Plugin-Sektionen bevorzugen ihre eigene UI — das
/// Plugin kennt seine Semantik und kann z. B. abhaengige Felder deaktivieren.
/// </para>
/// <para>
/// Implementiert ein Reader dieses Interface nicht, greift der Core auf das
/// generische <c>SettingsPanelBuilder</c>-Formular zurueck.
/// </para>
/// </summary>
public interface IAppReaderSettingsPanelProvider
{
    /// <summary>
    /// Erzeugt die plugin-eigene Settings-UI fuer die uebergebene Instanz.
    /// <para>
    /// Die uebergebene Instanz kann eine Arbeitskopie sein (Dialog-Working-Copy).
    /// Das Panel MUSS die uebergebene Instanz bearbeiten und darf nicht auf eine
    /// eigene, interne Kopie schreiben.
    /// </para>
    /// </summary>
    Control CreateSettingsPanel(object settingsInstance);
}
