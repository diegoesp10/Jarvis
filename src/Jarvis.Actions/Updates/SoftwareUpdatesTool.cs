using System.ComponentModel;
using Jarvis.Actions.Applications;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Updates;

internal sealed record SoftwareUpdatesArguments(
    [Description("check_apps lists app updates, update_apps installs them, check_windows opens Windows Update and checks for Windows updates.")]
    UpdateAction Action,
    [Description("For update_apps: the app to update as the user said it. Leave empty to update every app.")]
    string? App = null);

internal sealed class SoftwareUpdatesTool(IPackageManager packages, IShellLauncher shell) : AssistantTool<SoftwareUpdatesArguments>
{
    public const string WindowsUpdateUri = "ms-settings:windowsupdate-action";

    public override string Name => "software_updates";

    public override string Description =>
        "Checks for and installs updates of the installed apps with winget, or opens Windows Update to check for and "
        + "install Windows updates. The tool itself asks the user to confirm before installing anything, so call it directly.";

    protected override async Task<string> ExecuteAsync(SoftwareUpdatesArguments args, ToolContext context, CancellationToken ct) =>
        args.Action switch
        {
            UpdateAction.CheckApps => Describe(await packages.ListUpdatesAsync(ct)),
            UpdateAction.UpdateApps => await UpdateAsync(args.App, context, ct),
            UpdateAction.CheckWindows => CheckWindows(),
            _ => throw new ArgumentOutOfRangeException(nameof(args), args.Action, null),
        };

    private async Task<string> UpdateAsync(string? app, ToolContext context, CancellationToken ct)
    {
        var updates = await packages.ListUpdatesAsync(ct);
        if (updates.Count == 0)
            return "Every app is already up to date.";

        if (string.IsNullOrWhiteSpace(app))
            return await ConfirmThenUpgradeAsync(context, $"¿Actualizo las {updates.Count} aplicaciones que tienen actualización?", null, $"{updates.Count} apps", ct);

        var package = AppNameMatcher.FindBest(app, updates, update => update.Name)
            ?? AppNameMatcher.FindBest(app, updates, update => update.Id);
        return package is null
            ? $"No update is available for '{app}'. {Describe(updates)}"
            : await ConfirmThenUpgradeAsync(context, $"¿Actualizo {package.Name}?", package, package.Name, ct);
    }

    private async Task<string> ConfirmThenUpgradeAsync(
        ToolContext context,
        string question,
        PackageUpdate? package,
        string what,
        CancellationToken ct)
    {
        if (!await context.Confirmation.ConfirmAsync(question, ct))
            return $"The user did not confirm, so {what} will not be updated.";

        packages.StartUpgrade(package);
        return $"Started updating {what} in a window on screen. Some installers may ask for permission there.";
    }

    private string CheckWindows()
    {
        shell.Open(WindowsUpdateUri);
        return "Opened Windows Update and started checking. Windows downloads and installs the updates from there.";
    }

    private static string Describe(IReadOnlyList<PackageUpdate> updates) =>
        updates.Count == 0
            ? "Every app is already up to date."
            : $"{updates.Count} apps have updates: "
                + string.Join("; ", updates.Select(update => $"{update.Name} {update.Version} -> {update.Available}"))
                + ".";
}
