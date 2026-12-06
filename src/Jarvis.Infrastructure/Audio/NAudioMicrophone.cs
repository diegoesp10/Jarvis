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
            LogDeviceOnce(device.FriendlyName);

            await using var recorder = new WasapiRecorderBuilder().WithFormat(Format).WithDevice(device).Build();
            var frames = new FrameBuilder((int)(AudioFormat.InputSampleRate * settings.FrameDuration.TotalSeconds));
            var completed = new Queue<ReadOnlyMemory<float>>();

            await foreach (var buffer in recorder.CaptureAsync(ct))
            {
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

    private void LogDeviceOnce(string device)
    {
        if (Interlocked.Exchange(ref lastDevice, device) != device)
            LogMicrophone(device);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Microphone: {Device}")]
    private partial void LogMicrophone(string device);
}
