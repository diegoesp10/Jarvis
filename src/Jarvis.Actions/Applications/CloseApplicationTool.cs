using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Applications;

internal sealed record CloseApplicationArguments(
    [Description("Name of the open application as the user said it, for example Chrome or Word.")] string Name);

internal sealed class CloseApplicationTool(IRunningApps runningApps) : AssistantTool<CloseApplicationArguments>
{
    public override string Name => "close_application";

    public override string Description =>
        "Closes the windows of an open application. The application can still ask to save unsaved work.";

    protected override Task<string> ExecuteAsync(CloseApplicationArguments args, ToolContext context, CancellationToken ct)
    {
        var targets = AppNameMatcher.FindAllBest(args.Name, runningApps.List(), app => app.Names);
        if (targets.Count == 0)
            return Task.FromResult($"No open application matches '{args.Name}'.");

        var closed = targets.Where(app => runningApps.Close(app.ProcessId)).Select(app => app.DisplayName).Distinct().ToList();
        return Task.FromResult(closed.Count == 0
            ? $"{targets[0].DisplayName} did not accept the request to close."
            : $"Asked {string.Join(", ", closed)} to close.");
    }
}
