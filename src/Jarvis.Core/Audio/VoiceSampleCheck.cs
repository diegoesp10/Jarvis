namespace Jarvis.Core.Audio;

public enum VoiceSampleIssue
{
    None,
    TooShort,
    TooQuiet,
    Clipped,
}

public static class VoiceSampleCheck
{
    public static readonly TimeSpan MinimumDuration = TimeSpan.FromSeconds(1.2);

    private const float QuietLevel = 0.006f;
    private const float ClipLevel = 0.99f;
    private const double ClippedShare = 0.002;
    private const double LoudFramesShare = 0.8;
    private static readonly TimeSpan FrameLength = TimeSpan.FromMilliseconds(30);

    public static VoiceSampleIssue Inspect(AudioClip sample)
    {
        if (sample.Duration < MinimumDuration)
            return VoiceSampleIssue.TooShort;

        var samples = sample.Samples.Span;
        if (ClippedCount(samples) > samples.Length * ClippedShare)
            return VoiceSampleIssue.Clipped;

        return SpeechLevel(samples, (int)(FrameLength.TotalSeconds * sample.SampleRate)) < QuietLevel
            ? VoiceSampleIssue.TooQuiet
            : VoiceSampleIssue.None;
    }

    private static int ClippedCount(ReadOnlySpan<float> samples)
    {
        var clipped = 0;
        foreach (var value in samples)
        {
            if (MathF.Abs(value) >= ClipLevel)
                clipped++;
        }

        return clipped;
    }

    private static float SpeechLevel(ReadOnlySpan<float> samples, int frameSize)
    {
        var frames = new float[Math.Max(1, samples.Length / frameSize)];
        for (var frame = 0; frame < frames.Length; frame++)
        {
            var slice = samples.Slice(frame * frameSize, Math.Min(frameSize, samples.Length - (frame * frameSize)));
            var energy = 0f;
            foreach (var value in slice)
                energy += value * value;

            frames[frame] = MathF.Sqrt(energy / Math.Max(1, slice.Length));
        }

        Array.Sort(frames);
        return frames[(int)((frames.Length - 1) * LoudFramesShare)];
    }
}
