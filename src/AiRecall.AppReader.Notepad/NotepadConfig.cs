using System.ComponentModel;
using System.Text.Json.Serialization;

namespace AiRecall.AppReader.Notepad;

/// <summary>Notepad-Plugin-Settings (Spec 0020 §Plugin-Settings).</summary>
public sealed class NotepadConfig
{
    [Description("Maximaler Notepad-Buffer (KB), der ausgelesen wird.")]
    [JsonPropertyName("maxBufferKB")]
    public int MaxBufferKB { get; set; } = 256;
}
