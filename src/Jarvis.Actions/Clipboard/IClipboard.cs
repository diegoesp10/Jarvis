namespace Jarvis.Actions.Clipboard;

internal interface IClipboard
{
    Task<string?> ReadTextAsync(CancellationToken ct);

    Task WriteTextAsync(string text, CancellationToken ct);
}
