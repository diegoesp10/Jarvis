namespace Jarvis.Actions.Desktop;

public sealed class DesktopOptions
{
    public const string SectionName = "Jarvis:Desktop";

    public IReadOnlyList<string> ProtectedApps { get; set; } = [];
}
