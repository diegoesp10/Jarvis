using Jarvis.Core.Audio;

namespace Jarvis.Core.Speech;

public interface ISpeechToText
{
    Task<string> TranscribeAsync(AudioClip audio, CancellationToken ct);
}
