using System.Collections.Frozen;
using System.Text.RegularExpressions;
using Jarvis.Actions.Desktop;

namespace Jarvis.Actions.Power;

internal static partial class ShutdownRiskDetector
{
    private const string WindowsUpdateWorker = "TiWorker";

    private static readonly FrozenSet<string> Installers = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, "msiexec", "winget", "wusa", "setup", "install", "installer");

    private static readonly string[] InstallerPrefixes = ["setup", "install", "unins"];

    public static IReadOnlyList<ShutdownRisk> Find(IEnumerable<DesktopWindow> windows, IEnumerable<string> processes)
    {
        var running = processes.ToList();
        var unsaved = windows
            .Where(window => HasUnsavedChanges(window.Title))
            .Select(window => new ShutdownRisk(ShutdownRiskKind.UnsavedWork, window.App));
        var installing = running
            .Where(IsInstaller)
            .Select(process => new ShutdownRisk(ShutdownRiskKind.Installing, process));
        var updating = running.Any(process => process.Equals(WindowsUpdateWorker, StringComparison.OrdinalIgnoreCase))
            ? [new ShutdownRisk(ShutdownRiskKind.UpdatingWindows, WindowsUpdateWorker)]
            : Array.Empty<ShutdownRisk>();

        return [.. unsaved.Concat(installing).Concat(updating).DistinctBy(risk => (risk.Kind, risk.Source.ToUpperInvariant()))];
    }

    public static bool HasUnsavedChanges(string title)
    {
        var trimmed = title.TrimStart();
        return trimmed.StartsWith('*') || trimmed.StartsWith('●') || trimmed.StartsWith('•') || UnsavedSuffix().IsMatch(trimmed);
    }

    private static bool IsInstaller(string process) =>
        Installers.Contains(process) || InstallerPrefixes.Any(prefix => process.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex(@"\S\*\s+[-–—]\s")]
    private static partial Regex UnsavedSuffix();
}
