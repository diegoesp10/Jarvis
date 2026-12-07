using System.ComponentModel.DataAnnotations;

namespace Jarvis.Core.Pipeline;

public sealed class PipelineOptions
{
    public const string SectionName = "Jarvis:Pipeline";

    [MinLength(1)]
    public string[] WakeWords { get; set; } = [];

    public string WakeAcknowledgement { get; set; } = string.Empty;

    public string FailureMessage { get; set; } = "Lo siento, algo ha fallado y no he podido responder.";

    public string FreshStartReply { get; set; } = "Vale, empezamos de cero.";

    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan ListenTimeout { get; set; } = TimeSpan.FromSeconds(8);

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan FollowUpWindow { get; set; } = TimeSpan.FromSeconds(6);

    public bool BargeIn { get; set; } = true;

    [Range(typeof(TimeSpan), "00:00:00", "00:00:05")]
    public TimeSpan BargeInMinSpeech { get; set; } = TimeSpan.FromMilliseconds(600);

    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan ErrorBackoff { get; set; } = TimeSpan.FromSeconds(2);
}
