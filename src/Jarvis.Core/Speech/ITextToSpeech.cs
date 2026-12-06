using Jarvis.Core.Audio;

namespace Jarvis.Core.Speech;

public interface ITextToSpeech
{
    Task<AudioClip> SynthesizeAsync(string text, CancellationToken ct);
}
