using System.Diagnostics.CodeAnalysis;
using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Microsoft.Extensions.Options;
using SherpaOnnx;

namespace Jarvis.Infrastructure.VoiceActivity;

internal sealed class SileroVoiceActivityDetector : IVoiceActivityDetector, IDisposable
{
    private const int SileroWindowSize = 512;

    private readonly VoiceActivityDetector vad;

    public SileroVoiceActivityDetector(IOptions<VoiceActivityOptions> options)
    {
        var settings = options.Value;

        var config = new VadModelConfig();
        config.SileroVad.Model = settings.ModelPath;
        config.SileroVad.Threshold = settings.Threshold;
        config.SileroVad.MinSilenceDuration = (float)settings.MinSilenceDuration.TotalSeconds;
        config.SileroVad.MinSpeechDuration = (float)settings.MinSpeechDuration.TotalSeconds;
        config.SileroVad.MaxSpeechDuration = (float)settings.MaxSpeechDuration.TotalSeconds;
        config.SileroVad.WindowSize = SileroWindowSize;
        config.SampleRate = AudioFormat.InputSampleRate;
        config.NumThreads = 1;
        config.Provider = "cpu";

        vad = new VoiceActivityDetector(config, bufferSizeInSeconds: (float)settings.MaxSpeechDuration.TotalSeconds * 2);
    }

    public bool IsSpeechActive => vad.IsSpeechDetected();

    public bool TryGetUtterance(ReadOnlySpan<float> samples, [NotNullWhen(true)] out AudioClip? utterance)
    {
        vad.AcceptWaveform(samples.ToArray());

        if (vad.IsEmpty())
        {
            utterance = null;
            return false;
        }

        utterance = new AudioClip(vad.Front().Samples, AudioFormat.InputSampleRate);
        vad.Clear();
        return true;
    }

    public void Reset()
    {
        vad.Clear();
        vad.Reset();
    }

    public void Dispose() => vad.Dispose();
}
