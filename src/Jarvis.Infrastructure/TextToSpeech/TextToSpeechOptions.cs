using System.ComponentModel.DataAnnotations;
using Jarvis.Infrastructure.Models;

namespace Jarvis.Infrastructure.TextToSpeech;

public sealed class TextToSpeechOptions : IModelOptions
{
    public const string SectionName = "Jarvis:TextToSpeech";

    [Required]
    public string ModelPath { get; set; } = "sherpa-onnx-supertonic-3-tts-int8-2026-05-11";

    [Required, RegularExpression("^[a-z]{2}$")]
    public string Language { get; set; } = "es";

    [Range(0, 1000)]
    public int SpeakerId { get; set; }

    [Range(0.5, 2.0)]
    public float Speed { get; set; } = 1.0f;

    [Range(1, 32)]
    public int NumSteps { get; set; } = 5;

    [Range(1, 16)]
    public int NumThreads { get; set; } = 4;
}
