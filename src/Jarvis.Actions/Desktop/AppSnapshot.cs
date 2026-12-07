namespace Jarvis.Actions.Desktop;

internal sealed record AppSnapshot(DesktopWindow Window, IReadOnlyList<UiElement> Elements, int Omitted);
