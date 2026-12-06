using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jarvis.Core.Pipeline;

public sealed partial class AssistantWorker(IVoicePipeline pipeline, AssistantActivity activity, ILogger<AssistantWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        activity.StateChanged += OnStateChanged;
        try
        {
            await pipeline.RunAsync(stoppingToken);
        }
        finally
        {
            activity.StateChanged -= OnStateChanged;
        }
    }

    private void OnStateChanged(object? sender, AssistantState state) => LogStateChanged(state);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Jarvis → {State}")]
    private partial void LogStateChanged(AssistantState state);
}
