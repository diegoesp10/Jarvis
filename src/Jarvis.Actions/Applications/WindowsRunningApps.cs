using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics;

namespace Jarvis.Actions.Applications;

internal sealed class WindowsRunningApps : IRunningApps
{
    private static readonly FrozenSet<string> ShellProcesses = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        "explorer", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "TextInputHost", "LockApp");

    private static readonly string[] TitleSeparators = [" - ", " — ", " – ", ": "];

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
        var description = DescriptionOf(process);
        var titleName = AppNameInTitle(process.MainWindowTitle);
        string[] names = [process.ProcessName, .. new[] { description, titleName }.OfType<string>()];
        return new RunningApp(process.Id, description ?? titleName ?? process.ProcessName, names);
    }

    private static string? DescriptionOf(Process process)
    {
        try
        {
            return process.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } description ? description : null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    private static string? AppNameInTitle(string title)
    {
        var name = title.Split(TitleSeparators, StringSplitOptions.TrimEntries)[^1];
        return name.Length > 0 ? name : null;
    }
}
