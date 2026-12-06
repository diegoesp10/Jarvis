using System.Runtime.InteropServices;
using Jarvis.Core.Audio;
using Jarvis.Core.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Jarvis.Infrastructure.Audio;

internal sealed partial class NAudioSpeaker(
    IOptions<AudioOptions> options,
    AssistantActivity activity,
    ILogger<NAudioSpeaker> logger) : IAudioOutput
{
    private readonly AudioOptions settings = options.Value;
    private string? lastDevice;

    public async Task PlayAsync(AudioClip clip, CancellationToken ct)
    {
        if (clip.Samples.IsEmpty)
            return;

        using var device = AudioDevices.Resolve(DataFlow.Render, settings.OutputDevice);
        LogDeviceOnce(device.FriendlyName);

        await using var player = new WasapiPlayerBuilder().WithDevice(device).Build();
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        player.PlaybackStopped += (_, e) =>
        {
            if (e.Exception is null)
                finished.TrySetResult();
            else
                finished.TrySetException(e.Exception);
        };

        player.Init(new ClipWaveProvider(clip, activity));
        player.Play();
        try
        {
            await using (ct.Register(player.Stop))
                await finished.Task;
        }
        finally
        {
            activity.ReportSilence(AudioDirection.Output);
        }

        ct.ThrowIfCancellationRequested();
    }

    private void LogDeviceOnce(string device)
    {
        if (Interlocked.Exchange(ref lastDevice, device) != device)
            LogSpeakers(device);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Speakers: {Device}")]
    private partial void LogSpeakers(string device);

    private sealed class ClipWaveProvider(AudioClip clip, AssistantActivity activity) : IWaveProvider
    {
        private int position;

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(clip.SampleRate, 1);

        public int Read(Span<byte> buffer)
        {
            var remaining = MemoryMarshal.AsBytes(clip.Samples.Span)[position..];
            var count = Math.Min(remaining.Length, buffer.Length);
            remaining[..count].CopyTo(buffer);
            activity.ReportLevel(AudioDirection.Output, MemoryMarshal.Cast<byte, float>(buffer[..count]));
            position += count;
            return count;
        }
    }
}
