using System.Globalization;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Time;

internal sealed class GetCurrentTimeTool(TimeProvider timeProvider) : AssistantTool<NoArguments>
{
    public override string Name => "get_current_time";

    public override string Description => "Gets the current local date and time, including the day of the week.";

    protected override Task<string> ExecuteAsync(NoArguments args, ToolContext context, CancellationToken ct) =>
        Task.FromResult(timeProvider.GetLocalNow().ToString("F", CultureInfo.CurrentCulture));
}
