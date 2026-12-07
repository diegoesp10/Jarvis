using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed record TypeTextArguments(
    [Description("The exact text to type.")] string Text,
    [Description("Number of the field from read_app. Leave empty to type where the cursor already is.")] int? Id = null,
    [Description("True to replace what the field already contains.")] bool ReplaceExisting = false,
    [Description("True to press Enter after typing, for example to search or send.")] bool PressEnter = false);

internal sealed class TypeTextTool(IDesktop desktop) : AssistantTool<TypeTextArguments>
{
    public override string Name => "type_text";

    public override string Description =>
        "Types text into a field of the app read last with read_app, optionally pressing Enter. It never types into "
        + "password fields. The tool itself asks Diego to confirm before sending anything that is not a search.";

    protected override async Task<string> ExecuteAsync(TypeTextArguments args, ToolContext context, CancellationToken ct)
    {
        if (desktop.Target is not { } window)
            return "No app is being controlled yet. Read the app first with read_app.";

        UiElement? field = null;
        if (args.Id is { } id && (field = desktop.Element(id)) is null)
            return $"There is no element {id}. Read the app again with read_app.";

        if (field?.Is(UiStates.Password) == true)
            return "That is a password field. Jarvis never types passwords; Diego types them himself.";

        if (args.PressEnter
            && !DesktopGuard.IsSearchField(field ?? await desktop.FocusedAsync(ct))
            && !await context.Confirmation.ConfirmAsync($"¿Escribo «{args.Text}» y lo envío en {window.App}?", ct))
            return "Diego did not confirm, so nothing was typed or sent.";

        await desktop.TypeAsync(args.Id, args.Text, args.ReplaceExisting, args.PressEnter, ct);
        var target = field is null ? window.App : $"{SnapshotText.Describe(field)} in {window.App}";
        return $"Typed \"{args.Text}\"{(args.PressEnter ? " and pressed Enter" : string.Empty)} into {target}. Read the app again to see the result.";
    }
}
