using Jarvis.Core.Audio;

namespace Jarvis.Core.Tests.Audio;

public sealed class AudioLevelTests
{
    [Fact]
    public void Silence_is_zero() =>
        Assert.Equal(0f, AudioLevel.Measure(AudioDirection.Input, new float[1600]).Value);

    [Fact]
    public void Loud_audio_saturates_at_one() =>
        Assert.Equal(1f, AudioLevel.Measure(AudioDirection.Input, Enumerable.Repeat(0.5f, 1600).ToArray()).Value);

    [Fact]
    public void Normal_speech_is_in_between()
    {
        var speech = Enumerable.Range(0, 1600).Select(i => 0.03f * MathF.Sin(i * 0.2f)).ToArray();

        var level = AudioLevel.Measure(AudioDirection.Output, speech);

        Assert.InRange(level.Value, 0.3f, 0.9f);
        Assert.Equal(AudioDirection.Output, level.Direction);
    }
}
