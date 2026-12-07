using System.ComponentModel.DataAnnotations;

namespace Jarvis.Infrastructure.Audio;

public sealed class AudioOptions
{
    public const string SectionName = "Jarvis:Audio";

    internal const string StandardCapture = "standard";
    internal const string VoiceProcessingCapture = "voice-processing";

    public string? InputDevice { get; set; }

    public string? OutputDevice { get; set; }

    [Range(typeof(TimeSpan), "00:00:00.010", "00:00:00.500")]
    public TimeSpan FrameDuration { get; set; } = TimeSpan.FromMilliseconds(100);

    public bool VoiceProcessing { get; set; } = true;

    [Range(0, 100)]
    public int DuckOthersTo { get; set; } = 30;

    internal string CaptureProfile => VoiceProcessing ? VoiceProcessingCapture : StandardCapture;
}
