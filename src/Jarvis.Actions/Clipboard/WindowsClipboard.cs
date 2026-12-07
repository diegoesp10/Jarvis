using Jarvis.Actions.Shell;

namespace Jarvis.Actions.Clipboard;

internal sealed class WindowsClipboard : IClipboard
{
    public Task<string?> ReadTextAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return StaThread.RunAsync(() => System.Windows.Forms.Clipboard.ContainsText() ? System.Windows.Forms.Clipboard.GetText() : null);
    }

    public Task WriteTextAsync(string text, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return StaThread.RunAsync(() =>
        {
            System.Windows.Forms.Clipboard.SetText(text);
            return true;
        });
    }
}
