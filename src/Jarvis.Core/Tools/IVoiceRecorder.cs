using Jarvis.Core.Audio;

namespace Jarvis.Core.Tools;

public interface IVoiceRecorder
{
    Task<AudioClip?> RecordAsync(string prompt, CancellationToken ct);
}
