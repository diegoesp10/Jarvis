using Jarvis.Core.Audio;

namespace Jarvis.Core.Tests.Audio;

public sealed class VoiceSampleCheckTests
{
    [Theory]
    [InlineData(2.5, 0.1f, VoiceSampleIssue.None)]
    [InlineData(0.6, 0.1f, VoiceSampleIssue.TooShort)]
    [InlineData(2.5, 0.001f, VoiceSampleIssue.TooQuiet)]
    [InlineData(2.5, 1.0f, VoiceSampleIssue.Clipped)]
    public void Judges_whether_a_phrase_is_good_enough_to_learn_from(double seconds, float amplitude, VoiceSampleIssue expected) =>
        Assert.Equal(expected, VoiceSampleCheck.Inspect(Tone(seconds, amplitude)));

    private static AudioClip Tone(double seconds, float amplitude)
    {
        var samples = new float[(int)(seconds * AudioFormat.InputSampleRate)];
        for (var index = 0; index < samples.Length; index++)
            samples[index] = amplitude * MathF.Sin(2 * MathF.PI * 220 * index / AudioFormat.InputSampleRate);

        return new AudioClip(samples, AudioFormat.InputSampleRate);
    }
}
