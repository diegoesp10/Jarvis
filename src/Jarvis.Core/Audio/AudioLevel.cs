namespace Jarvis.Core.Audio;

public enum AudioDirection
{
    Input,
    Output,
}

public readonly record struct AudioLevel(AudioDirection Direction, float Value)
{
    private const float FloorDecibels = -60f;
    private const float CeilingDecibels = -12f;

    public static AudioLevel Silence(AudioDirection direction) => new(direction, 0f);

    public static AudioLevel Measure(AudioDirection direction, ReadOnlySpan<float> samples)
    {
        if (samples.IsEmpty)
            return Silence(direction);

        var sumOfSquares = 0f;
        foreach (var sample in samples)
            sumOfSquares += sample * sample;

        var rms = MathF.Sqrt(sumOfSquares / samples.Length);
        var decibels = 20f * MathF.Log10(MathF.Max(rms, 1e-9f));
        return new(direction, Math.Clamp((decibels - FloorDecibels) / (CeilingDecibels - FloorDecibels), 0f, 1f));
    }
}
