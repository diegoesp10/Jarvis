namespace Jarvis.Actions.Desktop;

internal interface IDesktop
{
    DesktopWindow? Target { get; }

    UiElement? Element(int id);

    Task<IReadOnlyList<DesktopWindow>> ListWindowsAsync(CancellationToken ct);

    Task<DesktopWindow?> FindWindowAsync(string app, CancellationToken ct);

    Task<AppSnapshot> InspectAsync(DesktopWindow window, string? filter, CancellationToken ct);

    Task<UiElement?> FocusedAsync(CancellationToken ct);

    Task ClickAsync(int id, ClickKind kind, CancellationToken ct);

    Task TypeAsync(int? id, string text, bool replace, bool submit, CancellationToken ct);

    Task PressAsync(IReadOnlyList<KeyChord> chords, CancellationToken ct);

    Task ScrollAsync(int? id, ScrollDirection direction, int times, CancellationToken ct);

    Task<byte[]> CaptureAsync(DesktopWindow? window, CancellationToken ct);

    Task<bool> PressPlayAsync(DesktopWindow window, TimeSpan timeout, CancellationToken ct);
}
