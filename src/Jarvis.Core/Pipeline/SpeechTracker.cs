using Jarvis.Core.Audio;
using Jarvis.Core.Speech;

namespace Jarvis.Core.Pipeline;

internal sealed class SpeechTracker(IVoiceActivityDetector voiceActivity)
{
    private readonly List<float> ongoing = [];

    public bool IsSpeechActive => voiceActivity.IsSpeechActive;

    public TimeSpan OngoingDuration => DurationOf(ongoing.Count);

    public AudioClip? Accept(ReadOnlyMemory<float> frame)
    {
        if (voiceActivity.TryGetUtterance(frame.Span, out var utterance))
        {
            ongoing.Clear();
            return utterance;
        }

        if (voiceActivity.IsSpeechActive)
            ongoing.AddRange(frame.Span);
        else
            ongoing.Clear();

        return null;
    }

    public AudioClip Recent(TimeSpan window)
    {
        var count = Math.Min(ongoing.Count, (int)(window.TotalSeconds * AudioFormat.InputSampleRate));
        return new AudioClip(ongoing[^count..].ToArray(), AudioFormat.InputSampleRate);
    }

    public void Reset()
    {
        voiceActivity.Reset();
        ongoing.Clear();
    }

    private static TimeSpan DurationOf(int samples) => TimeSpan.FromSeconds((double)samples / AudioFormat.InputSampleRate);
}
