using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed record ClickElementArguments(
    [Description("The number read_app gave the element.")] int Id,
    [Description("click for buttons, links and tabs; double_click to open or play items in lists; right_click for context menus.")]
    ClickKind Kind = ClickKind.Click);

internal sealed class ClickElementTool(IDesktop desktop) : AssistantTool<ClickElementArguments>
{
    public override string Name => "click_element";

    public override string Description =>
        "Clicks an element of the app read last with read_app, by its number. The tool itself asks Diego to confirm "
        + "sensitive buttons such as send, buy, pay or delete, so call it directly.";

    protected override async Task<string> ExecuteAsync(ClickElementArguments args, ToolContext context, CancellationToken ct)
    {
        if (desktop.Element(args.Id) is not { } element || desktop.Target is not { } window)
            return $"There is no element {args.Id}. Read the app again with read_app.";

        if (DesktopGuard.IsSensitive(element) && !await context.Confirmation.ConfirmAsync($"¿Pulso «{element.Name}» en {window.App}?", ct))
            return $"Diego did not confirm, so {SnapshotText.Describe(element)} was not clicked.";

        await desktop.ClickAsync(args.Id, args.Kind, ct);
        return $"Clicked {SnapshotText.Describe(element)} in {window.App}. Read the app again to see the result.";
    }
}
