namespace Jarvis.Actions.Desktop;

internal sealed record DesktopWindow(nint Handle, string Title, string App, string ProcessName, IReadOnlyList<string> Names)
{
    public bool WakesAccessibilityLazily { get; init; }
}
