namespace Jarvis.Core.Audio;

public sealed record AudioClip(ReadOnlyMemory<float> Samples, int SampleRate)
{
    public int SampleRate { get; } = SampleRate > 0
        ? SampleRate
        : throw new ArgumentOutOfRangeException(nameof(SampleRate), SampleRate, "Sample rate must be positive.");

    public TimeSpan Duration => TimeSpan.FromSeconds((double)Samples.Length / SampleRate);
}
