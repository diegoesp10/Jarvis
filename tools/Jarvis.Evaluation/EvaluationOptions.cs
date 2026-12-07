using System.ComponentModel.DataAnnotations;

namespace Jarvis.Evaluation;

internal sealed class EvaluationOptions
{
    public const string SectionName = "Jarvis:Evaluation";

    [Required]
    public string Cases { get; set; } = "cases.json";

    public string? Category { get; set; }

    [Range(1, 20)]
    public int Repetitions { get; set; } = 1;

    [Required]
    public string ReportFolder { get; set; } = "evaluation-results";
}
