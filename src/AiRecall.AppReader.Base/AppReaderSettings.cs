using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

using AiRecall.Core.Configuration;

namespace AiRecall.AppReader.Base;

/// <summary>
/// Hilfsfunktionen fuer plugin-eigene Settings (Spec 0020).
/// <para>
/// Stellt den generischen Lade-/Speicher-Mechanismus bereit, damit jedes Plugin
/// nur <c>LoadInto</c>/<c>Save</c> aufrufen muss — ohne eigene JSON-Logik.
/// </para>
/// </summary>
public static class AppReaderSettings
{
    /// <summary>
    /// Laedt <paramref name="node"/> in <paramref name="target"/> und ersetzt die
    /// Werte der Instanz. <c>null</c> → Defaults. Unbekannte Felder im JSON
    /// werden ignoriert (Forward-Compat: aeltere App-Versionen lesen neue
    /// Felder nicht).
    /// </summary>
    public static void LoadInto<T>(T target, JsonNode? node) where T : new()
    {
        ArgumentNullException.ThrowIfNull(target);

        var fresh = node is null
            ? new T()
            : node.Deserialize<T>(ConfigJson.Options) ?? new T();

        foreach (var prop in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanWrite) continue;
            if (prop.GetIndexParameters().Length > 0) continue;
            prop.SetValue(target, prop.GetValue(fresh));
        }
    }

    /// <summary>Serialisiert eine Settings-Instanz zum JSON-Teilbaum.</summary>
    public static JsonNode Save<T>(T instance) where T : class
    {
        ArgumentNullException.ThrowIfNull(instance);
        return JsonSerializer.SerializeToNode(instance, ConfigJson.Options)
            ?? new JsonObject();
    }

    /// <summary>
    /// Erzeugt eine tiefe Kopie einer Settings-Instanz ueber den JSON-Weg
    /// (fuer Dialog-Arbeitskopien). Arbeitet mit dem Laufzeit-Typ, damit der
    /// Dialog beliebige Plugin-Settings kopieren kann, ohne sie zu kennen.
    /// </summary>
    public static object CloneInstance(object instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        var type = instance.GetType();
        var clone = Activator.CreateInstance(type)
            ?? throw new InvalidOperationException(
                $"Settings-Typ {type.Name} hat keinen parameterlosen Konstruktor.");
        var deserialized = Save(instance).Deserialize(type, ConfigJson.Options);
        if (deserialized is null) return clone;
        foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanWrite) continue;
            if (prop.GetIndexParameters().Length > 0) continue;
            prop.SetValue(clone, prop.GetValue(deserialized));
        }
        return clone;
    }

    /// <summary>
    /// Kopiert die Werte einer Settings-Instanz in eine andere (gleicher Typ).
    /// </summary>
    public static void CopyInto<T>(T target, T source) where T : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(source);
        foreach (var prop in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanWrite) continue;
            if (prop.GetIndexParameters().Length > 0) continue;
            prop.SetValue(target, prop.GetValue(source));
        }
    }

    /// <summary>
    /// Erzeugt eine tiefe Kopie einer Settings-Instanz ueber den JSON-Weg
    /// (fuer Dialog-Arbeitskopien).
    /// </summary>
    public static T Clone<T>(T instance) where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(instance);
        var clone = new T();
        LoadInto(clone, Save(instance));
        return clone;
    }
}
