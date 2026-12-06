namespace Jarvis.Core.Pipeline;

public interface IVoicePipeline
{
    Task RunAsync(CancellationToken ct);
}
