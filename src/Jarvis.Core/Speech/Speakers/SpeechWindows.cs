using Jarvis.Core.Audio;

namespace Jarvis.Core.Speech.Speakers;

public static class SpeechWindows
{
    public static IReadOnlyList<AudioClip> Of(AudioClip speech, TimeSpan length, TimeSpan hop, int maxWindows)
    {
        var size = (int)(length.TotalSeconds * speech.SampleRate);
        var step = Math.Max(1, (int)(hop.TotalSeconds * speech.SampleRate));
        var total = speech.Samples.Length;
        if (size <= 0 || maxWindows <= 1 || total <= size + (step / 2))
            return [speech];

        var lastStart = total - size;
        var count = Math.Min(maxWindows, 1 + (int)Math.Ceiling((double)lastStart / step));
        return [.. Enumerable.Range(0, count).Select(index => Slice(speech, Start(index, count, lastStart), size))];
    }

    private static int Start(int index, int count, int lastStart) =>
        (int)Math.Round((double)index * lastStart / (count - 1), MidpointRounding.AwayFromZero);

    private static AudioClip Slice(AudioClip speech, int start, int size) => speech with { Samples = speech.Samples.Slice(start, size) };
}
