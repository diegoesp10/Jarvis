using System.ComponentModel.DataAnnotations;
using Jarvis.Infrastructure.Models;

namespace Jarvis.Infrastructure.VoiceActivity;

public sealed class VoiceActivityOptions : IModelOptions
{
    public const string SectionName = "Jarvis:VoiceActivity";

    [Required]
    public string ModelPath { get; set; } = "silero_vad.onnx";

    [Range(0.0, 1.0)]
    public float Threshold { get; set; } = 0.5f;

    [Range(typeof(TimeSpan), "00:00:00.100", "00:00:05")]
    public TimeSpan MinSilenceDuration { get; set; } = TimeSpan.FromMilliseconds(700);

    [Range(typeof(TimeSpan), "00:00:00.050", "00:00:02")]
    public TimeSpan MinSpeechDuration { get; set; } = TimeSpan.FromMilliseconds(250);

    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan MaxSpeechDuration { get; set; } = TimeSpan.FromSeconds(20);
}
