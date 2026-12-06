namespace Jarvis.Core.Audio;

public interface IAudioOutput
{
    Task PlayAsync(AudioClip clip, CancellationToken ct);
}
