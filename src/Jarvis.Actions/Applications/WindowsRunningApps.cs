using System.Collections.Frozen;
using System.Diagnostics;

namespace Jarvis.Actions.Applications;

internal sealed class WindowsRunningApps : IRunningApps
{
    private static readonly FrozenSet<string> ShellProcesses = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        "explorer", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "TextInputHost", "LockApp");

    public IReadOnlyList<RunningApp> List()
    {
        List<RunningApp> apps = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id != Environment.ProcessId && process.MainWindowHandle != 0 && !ShellProcesses.Contains(process.ProcessName))
                    apps.Add(Describe(process));
            }
        }

        return apps;
    }

    public bool Close(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.CloseMainWindow();
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static RunningApp Describe(Process process)
    {
        var description = AppNames.DescriptionOf(process);
        var titleName = AppNames.AppNameInTitle(process.MainWindowTitle);
        string[] names = [process.ProcessName, .. new[] { description, titleName }.OfType<string>()];
        return new RunningApp(process.Id, description ?? titleName ?? process.ProcessName, names);
    }
}
