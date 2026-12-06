using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Applications;

internal sealed record OpenApplicationArguments(
    [Description("Name of the application as the user said it, for example Spotify or Bloc de notas.")] string Name);

internal sealed class OpenApplicationTool(IAppCatalog catalog, IShellLauncher shell) : AssistantTool<OpenApplicationArguments>
{
    public override string Name => "open_application";

    public override string Description => "Opens an application installed on the computer.";

    protected override async Task<string> ExecuteAsync(OpenApplicationArguments args, ToolContext context, CancellationToken ct)
    {
        var apps = await catalog.GetAppsAsync(ct);
        var app = AppNameMatcher.FindBest(args.Name, apps, installed => installed.Name);
        if (app is null)
            return $"No installed application matches '{args.Name}'.";

        shell.Open(app.LaunchTarget);
        return $"Opened {app.Name}.";
    }
}
