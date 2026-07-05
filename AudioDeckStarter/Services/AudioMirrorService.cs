using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AudioDeckStarter.Services;

/// <summary>
/// Mirrors the audio already playing on one render endpoint to additional render endpoints.
/// This is not the same as native system-wide multi-output routing: it is a loopback capture + playback bridge.
/// Expect some latency and possible format incompatibilities on unusual devices.
/// </summary>
public sealed class AudioMirrorService : IDisposable
{
    private readonly AudioService _audioService;
    private WasapiLoopbackCapture? _capture;
    private readonly List<MirrorTarget> _targets = [];

    public bool IsRunning => _capture is not null;

    public AudioMirrorService(AudioService audioService)
    {
        _audioService = audioService;
    }

    public void Restart(string sourceDeviceId, IEnumerable<string> targetDeviceIds)
    {
        Stop();

        var targets = targetDeviceIds
            .Where(id => !string.Equals(id, sourceDeviceId, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (targets.Count == 0) return;

        var sourceDevice = _audioService.GetDevice(sourceDeviceId);
        _capture = new WasapiLoopbackCapture(sourceDevice);

        foreach (var targetId in targets)
        {
            var targetDevice = _audioService.GetDevice(targetId);
            var buffer = new BufferedWaveProvider(_capture.WaveFormat)
            {
                BufferDuration = TimeSpan.FromMilliseconds(500),
                DiscardOnBufferOverflow = true
            };

            var output = new WasapiOut(targetDevice, AudioClientShareMode.Shared, true, 100);
            output.Init(buffer);
            output.Play();

            _targets.Add(new MirrorTarget(targetDevice, buffer, output));
        }

        _capture.DataAvailable += OnDataAvailable;
        _capture.RecordingStopped += (_, _) => StopOutputsOnly();
        _capture.StartRecording();
    }

    public void Stop()
    {
        if (_capture is not null)
        {
            _capture.DataAvailable -= OnDataAvailable;
            try { _capture.StopRecording(); } catch { }
            _capture.Dispose();
            _capture = null;
        }

        StopOutputsOnly();
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        foreach (var target in _targets)
        {
            target.Buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
        }
    }

    private void StopOutputsOnly()
    {
        foreach (var target in _targets)
        {
            try { target.Output.Stop(); } catch { }
            target.Output.Dispose();
            target.Device.Dispose();
        }
        _targets.Clear();
    }

    public void Dispose() => Stop();

    private sealed record MirrorTarget(MMDevice Device, BufferedWaveProvider Buffer, WasapiOut Output);
}
