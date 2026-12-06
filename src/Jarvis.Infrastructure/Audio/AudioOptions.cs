using System.ComponentModel.DataAnnotations;

namespace Jarvis.Infrastructure.Audio;

public sealed class AudioOptions
{
    public const string SectionName = "Jarvis:Audio";

    public string? InputDevice { get; set; }

    public string? OutputDevice { get; set; }

    [Range(typeof(TimeSpan), "00:00:00.010", "00:00:00.500")]
    public TimeSpan FrameDuration { get; set; } = TimeSpan.FromMilliseconds(100);
}
