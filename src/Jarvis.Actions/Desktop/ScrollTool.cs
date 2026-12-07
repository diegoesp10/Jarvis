using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed record ScrollArguments(
    [Description("Which way to scroll.")] ScrollDirection Direction = ScrollDirection.Down,
    [Description("How many mouse wheel steps, from 1 to 30.")] int Times = 5,
    [Description("Number of a list or panel from read_app to scroll inside it. Leave empty to scroll the whole window.")] int? Id = null);

internal sealed class ScrollTool(IDesktop desktop) : AssistantTool<ScrollArguments>
{
    private const int MaxTimes = 30;

    public override string Name => "scroll";

    public override string Description => "Scrolls the app read last with read_app, or one of its lists, to show more content.";

    protected override async Task<string> ExecuteAsync(ScrollArguments args, ToolContext context, CancellationToken ct)
    {
        if (desktop.Target is not { } window)
            return "No app is being controlled yet. Read the app first with read_app.";

        if (args.Id is { } id && desktop.Element(id) is null)
            return $"There is no element {id}. Read the app again with read_app.";

        await desktop.ScrollAsync(args.Id, args.Direction, Math.Clamp(args.Times, 1, MaxTimes), ct);
        return $"Scrolled {args.Direction.ToString().ToLowerInvariant()} in {window.App}. Read the app again to see what is shown now.";
    }
}
