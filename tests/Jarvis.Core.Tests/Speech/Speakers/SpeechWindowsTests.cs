using Jarvis.Core.Audio;
using Jarvis.Core.Speech.Speakers;

namespace Jarvis.Core.Tests.Speech.Speakers;

public sealed class SpeechWindowsTests
{
    private static readonly TimeSpan Length = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Hop = TimeSpan.FromSeconds(1);

    [Fact]
    public void A_short_utterance_is_judged_whole()
    {
        var speech = Clip(seconds: 2.4);

        Assert.Equal([speech], SpeechWindows.Of(speech, Length, Hop, maxWindows: 12));
    }

    [Fact]
    public void A_long_utterance_is_split_into_overlapping_windows_up_to_its_end()
    {
        var windows = SpeechWindows.Of(Clip(seconds: 5), Length, Hop, maxWindows: 12);

        Assert.Equal([0f, 1f, 2f, 3f], windows.Select(window => window.Samples.Span[0]));
        Assert.All(windows, window => Assert.Equal(Length, window.Duration));
    }

    [Fact]
    public void A_very_long_utterance_is_spread_over_the_maximum_number_of_windows()
    {
        var windows = SpeechWindows.Of(Clip(seconds: 20), Length, Hop, maxWindows: 12);

        Assert.Equal(12, windows.Count);
        Assert.Equal(0f, windows[0].Samples.Span[0]);
        Assert.Equal(18f, windows[^1].Samples.Span[0]);
    }

    private static AudioClip Clip(double seconds)
    {
        var samples = new float[(int)(seconds * AudioFormat.InputSampleRate)];
        for (var index = 0; index < samples.Length; index++)
            samples[index] = index / AudioFormat.InputSampleRate;

        return new AudioClip(samples, AudioFormat.InputSampleRate);
    }
}
