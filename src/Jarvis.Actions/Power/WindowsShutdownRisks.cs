using System.Diagnostics;
using Jarvis.Actions.Desktop;

namespace Jarvis.Actions.Power;

internal sealed class WindowsShutdownRisks(IDesktop desktop) : IShutdownRisks
{
    public async Task<IReadOnlyList<ShutdownRisk>> FindAsync(CancellationToken ct)
    {
        IReadOnlyList<DesktopWindow> windows;
        try
        {
            windows = await desktop.ListWindowsAsync(ct);
        }
        catch (DesktopException)
        {
            windows = [];
        }

        return ShutdownRiskDetector.Find(windows, ProcessNames());
    }

    private static List<string> ProcessNames()
    {
        List<string> names = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
                names.Add(process.ProcessName);
        }

        return names;
    }
}
