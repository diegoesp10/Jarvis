namespace Jarvis.Actions.Applications;

internal sealed record InstalledApp(string Name, string AppId)
{
    public string LaunchTarget => $@"shell:AppsFolder\{AppId}";
}
