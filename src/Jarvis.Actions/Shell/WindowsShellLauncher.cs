using System.Diagnostics;

namespace Jarvis.Actions.Shell;

internal sealed class WindowsShellLauncher : IShellLauncher
{
    public void Open(string target)
    {
        using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }
}
