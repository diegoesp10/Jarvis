using System.Diagnostics.CodeAnalysis;
using Jarvis.Core.Audio;

namespace Jarvis.Core.Speech;

public interface IVoiceActivityDetector
{
    bool IsSpeechActive { get; }

    bool TryGetUtterance(ReadOnlySpan<float> samples, [NotNullWhen(true)] out AudioClip? utterance);

    void Reset();
}
