using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiRecall.Core.Configuration;

/// <summary>
/// Zentrale JSON-Optionen fuer die gesamte Config-Persistenz (Spec 0020).
/// <para>
/// Werden von <see cref="ConfigSerializer"/> (Trigger), den Settings-Bridges
/// (AppReader.Base) und den Plugins selbst genutzt, damit Serialisierung und
/// Deserialisierung ueberall identisch sind: camelCase, eingerueckt, Enums als
/// camelCase-Strings, case-insensitive beim Lesen.
/// </para>
/// </summary>
public static class ConfigJson
{
    /// <summary>
    /// Shared options. Camel-Case-Property-Namen, Enum-Werte als camelCase-Strings
    /// (case-insensitive lesbar, damit bestehende PascalCase-Werte weiterhin
    /// geladen werden).
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = ConfigLoader.DocumentOptions.CommentHandling,
        AllowTrailingCommas = ConfigLoader.DocumentOptions.AllowTrailingCommas,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}
