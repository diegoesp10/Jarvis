namespace Jarvis.Core.Audio;

public interface IAudioInput
{
    IAsyncEnumerable<ReadOnlyMemory<float>> CaptureAsync(CancellationToken ct);
}
