using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed record ReadAppArguments(
    [Description("The open app or window as the user said it, for example Chrome, el navegador, Spotify, WhatsApp or Word.")] string App,
    [Description("Optional word to list only the elements that contain it, useful on long pages.")] string? Filter = null);

internal sealed class ReadAppTool(IDesktop desktop, DesktopGuard guard) : AssistantTool<ReadAppArguments>
{
    public override string Name => "read_app";

    public override string Description =>
        "Brings an open app or web page to the front and lists its visible buttons, links, fields and texts, each with a "
        + "number to use with click_element, type_text and scroll. Call it before acting on an app and again after "
        + "every change to see the result.";

    protected override async Task<string> ExecuteAsync(ReadAppArguments args, ToolContext context, CancellationToken ct)
    {
        if (await desktop.FindWindowAsync(args.App, ct) is not { } window)
            return $"No open window matches '{args.App}'. Open the app first with open_application.";

        if (guard.IsProtected(window))
            return DesktopGuard.ProtectedMessage(window);

        return SnapshotText.Render(await desktop.InspectAsync(window, args.Filter, ct));
    }
}
