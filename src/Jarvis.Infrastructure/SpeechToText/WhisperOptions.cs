using System.ComponentModel.DataAnnotations;
using Jarvis.Infrastructure.Models;

namespace Jarvis.Infrastructure.SpeechToText;

public sealed class WhisperOptions : IModelOptions
{
    public const string SectionName = "Jarvis:Whisper";

    [Required]
    public string ModelPath { get; set; } = "ggml-large-v3-turbo.bin";

    [Required, RegularExpression("^[a-z]{2}$")]
    public string Language { get; set; } = "es";

    public bool UseGpu { get; set; } = true;

    [Range(1, 32)]
    public int Threads { get; set; } = 4;

    [Range(1, 8)]
    public int BeamSize { get; set; } = 5;

    public string? Prompt { get; set; }
}
