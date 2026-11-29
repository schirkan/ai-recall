using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AiRecall.Core.Audio;

/// <summary>
/// Adapter, der den NAudio-3.x-<see cref="WasapiRecorder"/> hinter dem
/// NAudio-<see cref="IWaveIn"/>-Interface kapselt.
/// </summary>
/// <remarks>
/// <para>
/// NAudio 3.x markiert <c>WasapiCapture</c> und <c>WasapiLoopbackCapture</c> als
/// veraltet. Der Ersatz liefert die Audiodaten als <see cref="ReadOnlySpan{T}"/>
/// im <c>DataAvailable</c>-Event.
/// </para>
/// <para>
/// Der Adapter kopiert den Span in das <see cref="WaveInEventArgs"/>-Array,
/// damit die Aufnahme-Logic (WAV-Schreiben, Stop-Synchronisation, Dispose)
/// unveraendert bleiben kann. Das Format wird ueber
/// <see cref="WasapiRecorderBuilder.WithFormat(WaveFormat)"/> gesetzt und ist
/// damit vor dem Start fix.
/// </para>
/// </remarks>
internal sealed class WasapiRecorderAdapter : IWaveIn
{
    private readonly WasapiRecorder _recorder;

    private WasapiRecorderAdapter(WasapiRecorder recorder)
    {
        _recorder = recorder;
        _recorder.DataAvailable += OnDataAvailable;
        _recorder.RecordingStopped += OnRecordingStopped;
    }

    /// <summary>
    /// Erzeugt einen Adapter fuer Mikrofon-Aufnahme (<paramref name="loopback"/> =
    /// false) oder Loopback-Aufnahme (true) des angegebenen Geraets.
    /// </summary>
    public static WasapiRecorderAdapter Create(MMDevice device, bool loopback, WaveFormat requestedFormat)
    {
        ArgumentNullException.ThrowIfNull(device);

        var builder = new WasapiRecorderBuilder()
            .WithDevice(device)
            .WithSharedMode()
            .WithFormat(requestedFormat);

        if (loopback) builder.WithLoopbackCapture();

        return new WasapiRecorderAdapter(builder.Build());
    }

    /// <summary>
    /// Das Aufnahmeformat ist ueber den Builder gesetzt und damit vor dem
    /// Start fix; der Setter ist bewusst ein No-op.
    /// </summary>
    public WaveFormat WaveFormat
    {
        get => _recorder.WaveFormat;
        set { /* Format ist ueber WithFormat() gesetzt. */ }
    }

    public event EventHandler<WaveInEventArgs>? DataAvailable;

    public event EventHandler<StoppedEventArgs>? RecordingStopped;

    public void StartRecording() => _recorder.StartRecording();

    public void StopRecording() => _recorder.StopRecording();

    public void Dispose()
    {
        _recorder.DataAvailable -= OnDataAvailable;
        _recorder.RecordingStopped -= OnRecordingStopped;
        _recorder.Dispose();
    }

    private void OnDataAvailable(
        ReadOnlySpan<byte> buffer,
        AudioClientBufferFlags flags,
        long devicePosition,
        long qpcPosition)
    {
        if (buffer.Length == 0) return;

        // Der Span ist nur fuer die Dauer des Callbacks gueltig — Daten kopieren.
        var copy = buffer.ToArray();
        DataAvailable?.Invoke(this, new WaveInEventArgs(copy, copy.Length));
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e) =>
        RecordingStopped?.Invoke(this, e);
}
