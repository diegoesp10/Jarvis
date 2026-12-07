using System.ComponentModel;
using FlaUI.Core.WindowsAPI;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Desktop;

internal sealed record PressKeysArguments(
    [Description("Keys to press, for example ctrl+t, enter, escape, alt+left, ctrl+shift+n or page_down. Separate several presses with spaces.")]
    string Keys);

internal sealed class PressKeysTool(IDesktop desktop) : AssistantTool<PressKeysArguments>
{
    public override string Name => "press_keys";

    public override string Description =>
        "Presses keyboard shortcuts in the app read last with read_app, for example ctrl+t for a new browser tab, "
        + "ctrl+l to go to the address bar or space to pause a video.";

    protected override async Task<string> ExecuteAsync(PressKeysArguments args, ToolContext context, CancellationToken ct)
    {
        if (desktop.Target is not { } window)
            return "No app is being controlled yet. Read the app first with read_app.";

        var chords = KeyChord.ParseSequence(args.Keys);
        if (chords.Any(chord => chord.Keys.Contains(VirtualKeyShort.ENTER))
            && !DesktopGuard.IsSearchField(await desktop.FocusedAsync(ct))
            && !await context.Confirmation.ConfirmAsync($"¿Pulso {args.Keys} en {window.App}?", ct))
            return "Diego did not confirm, so no keys were pressed.";

        await desktop.PressAsync(chords, ct);
        return $"Pressed {args.Keys} in {window.App}.";
    }
}
