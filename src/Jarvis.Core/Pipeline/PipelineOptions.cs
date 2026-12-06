using System.ComponentModel.DataAnnotations;

namespace Jarvis.Core.Pipeline;

public sealed class PipelineOptions
{
    public const string SectionName = "Jarvis:Pipeline";

    [MinLength(1)]
    public string[] WakeWords { get; set; } = [];

    public string WakeAcknowledgement { get; set; } = string.Empty;

    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan ListenTimeout { get; set; } = TimeSpan.FromSeconds(8);

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan FollowUpWindow { get; set; } = TimeSpan.FromSeconds(6);

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan ErrorBackoff { get; set; } = TimeSpan.FromSeconds(2);
}
