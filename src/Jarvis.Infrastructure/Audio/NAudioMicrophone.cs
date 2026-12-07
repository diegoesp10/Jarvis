using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using Jarvis.Core.Audio;
using Jarvis.Core.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Jarvis.Infrastructure.Audio;

internal sealed partial class NAudioMicrophone(
    IOptions<AudioOptions> options,
    AssistantActivity activity,
    ILogger<NAudioMicrophone> logger) : IAudioInput
{
    private static readonly WaveFormat Format = WaveFormat.CreateIeeeFloatWaveFormat(AudioFormat.InputSampleRate, 1);

    private readonly AudioOptions settings = options.Value;
    private string? lastDevice;
    private volatile bool processingUnavailable;

    public async IAsyncEnumerable<ReadOnlyMemory<float>> CaptureAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var frames = Channel.CreateUnbounded<ReadOnlyMemory<float>>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pump = Task.Run(() => PumpAsync(frames.Writer, stop.Token), CancellationToken.None);
        try
        {
            await foreach (var frame in frames.Reader.ReadAllAsync(ct))
                yield return frame;
        }
        finally
        {
            await stop.CancelAsync();
            await pump;
        }
    }

    private async Task PumpAsync(ChannelWriter<ReadOnlyMemory<float>> writer, CancellationToken ct)
    {
        Exception? failure = null;
        try
        {
            using var device = AudioDevices.Resolve(DataFlow.Capture, settings.InputDevice);
            var processing = settings.VoiceProcessing && !processingUnavailable;
            LogDeviceOnce(device.FriendlyName, processing);

            var started = new StrongBox<bool>();
            try
            {
                await RecordAsync(device, processing, writer, started, ct);
            }
            catch (Exception ex) when (processing && !started.Value && !ct.IsCancellationRequested)
            {
                processingUnavailable = true;
                LogVoiceProcessingUnavailable(ex);
                await RecordAsync(device, processing: false, writer, started, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        finally
        {
            activity.ReportSilence(AudioDirection.Input);
            writer.TryComplete(failure);
        }
    }

    private async Task RecordAsync(
        MMDevice device,
        bool processing,
        ChannelWriter<ReadOnlyMemory<float>> writer,
        StrongBox<bool> started,
        CancellationToken ct)
    {
        using var duckingOptOut = processing ? OptOutOfSystemDucking() : null;
        await using var recorder = Open(device, processing);
        var frames = new FrameBuilder((int)(AudioFormat.InputSampleRate * settings.FrameDuration.TotalSeconds));
        var completed = new Queue<ReadOnlyMemory<float>>();

        await foreach (var buffer in recorder.CaptureAsync(ct))
        {
            started.Value = true;
            if (buffer.Flags.HasFlag(AudioClientBufferFlags.Silent))
            {
                frames.AppendSilence(buffer.Data.Length / sizeof(float), completed);
                activity.ReportSilence(AudioDirection.Input);
            }
            else
            {
                var samples = MemoryMarshal.Cast<byte, float>(buffer.Data.Span);
                frames.Append(samples, completed);
                activity.ReportLevel(AudioDirection.Input, samples);
            }

            while (completed.TryDequeue(out var frame))
                writer.TryWrite(frame);
        }
    }

    private static WasapiRecorder Open(MMDevice device, bool processing)
    {
        var builder = new WasapiRecorderBuilder().WithFormat(Format).WithDevice(device);
        return processing ? builder.WithCommunicationsMode().Build() : builder.Build();
    }

    private MMDevice? OptOutOfSystemDucking()
    {
        MMDevice? speakers = null;
        try
        {
            speakers = AudioDevices.Resolve(DataFlow.Render, settings.OutputDevice);
            speakers.AudioSessionManager.AudioSessionControl.SetDuckingPreference(true);
            return speakers;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or NotSupportedException)
        {
            speakers?.Dispose();
            LogDuckingOptOutFailed(ex);
            return null;
        }
    }

    private void LogDeviceOnce(string device, bool processing)
    {
        var description = processing ? $"{device} (echo and noise cancellation on)" : device;
        if (Interlocked.Exchange(ref lastDevice, description) != description)
            LogMicrophone(description);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Microphone: {Device}")]
    private partial void LogMicrophone(string device);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The microphone does not support Windows echo and noise cancellation; using it without")]
    private partial void LogVoiceProcessingUnavailable(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not stop Windows from lowering other sounds while the microphone is open")]
    private partial void LogDuckingOptOutFailed(Exception exception);
}
