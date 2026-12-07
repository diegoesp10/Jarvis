using System.ComponentModel.DataAnnotations;
using Jarvis.Core.Speech.Speakers;
using Jarvis.Infrastructure.Models;

namespace Jarvis.Infrastructure.SpeakerRecognition;

public sealed class SpeakerOptions : IValidatableObject
{
    public const string SectionName = "Jarvis:Speaker";

    private const int MaxEnrolledSamples = 40;

    public string ModelPath { get; set; } = string.Empty;

    [Range(0.0, 1.0)]
    public float Threshold { get; set; } = 0.5f;

    [Range(0.0, 1.0)]
    public float MinThreshold { get; set; } = 0.35f;

    [Range(0.0, 0.5)]
    public float AdaptMargin { get; set; } = 0.1f;

    [Range(0, 100)]
    public int MaxAdaptedSamples { get; set; } = 20;

    [Range(typeof(TimeSpan), "00:00:00.300", "00:00:05")]
    public TimeSpan MinSpeech { get; set; } = TimeSpan.FromMilliseconds(800);

    public string VoiceprintPath { get; set; } = string.Empty;

    [Range(1, 8)]
    public int NumThreads { get; set; } = 1;

    internal VoiceProfilePolicy Policy => new(Threshold, MinThreshold, AdaptMargin, MaxEnrolledSamples, MaxAdaptedSamples);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinThreshold > Threshold)
        {
            yield return new ValidationResult(
                $"{nameof(MinThreshold)} ({MinThreshold}) cannot be higher than {nameof(Threshold)} ({Threshold}).",
                [nameof(MinThreshold), nameof(Threshold)]);
        }
    }

    internal void Resolve(ModelsOptions models)
    {
        if (ModelPath.Length > 0)
            ModelPath = models.Resolve(ModelPath);

        if (VoiceprintPath.Length == 0)
            VoiceprintPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jarvis", "voiceprint.json");
    }
}
