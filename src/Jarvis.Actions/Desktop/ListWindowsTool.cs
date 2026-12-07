using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed class ListWindowsTool(IDesktop desktop, DesktopGuard guard) : AssistantTool<NoArguments>
{
    public override string Name => "list_open_windows";

    public override string Description => "Lists the windows open on the PC with the app each one belongs to.";

    protected override async Task<string> ExecuteAsync(NoArguments args, ToolContext context, CancellationToken ct)
    {
        var windows = await desktop.ListWindowsAsync(ct);
        return windows.Count == 0
            ? "No windows are open."
            : "Open windows: " + string.Join("; ", windows.Select(window => $"{window.App}: \"{window.Title}\"{(guard.IsProtected(window) ? " (protected)" : string.Empty)}"));
    }
}
