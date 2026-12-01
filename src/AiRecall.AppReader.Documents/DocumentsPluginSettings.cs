namespace AiRecall.AppReader.Documents;

/// <summary>
/// Gemeinsame Settings-Instanz des Documents-Plugins (Spec 0020 §Plugin-Settings).
/// <para>
/// Word, Excel und PowerPoint sind drei Reader, teilen sich aber EIN
/// Settings-Objekt — genau ein Plugin, eine Konfiguration.
/// </para>
/// </summary>
internal static class DocumentsPluginSettings
{
    /// <summary>Lebende Settings-Instanz des Documents-Plugins.</summary>
    public static readonly DocumentsConfig Value = new();
}
