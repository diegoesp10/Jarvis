using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Applications;

internal static class AppNames
{
    private static readonly string[] TitleSeparators = [" - ", " — ", " – ", ": "];

    private static readonly FrozenSet<string> Browsers = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, "chrome", "msedge", "firefox", "brave", "opera", "vivaldi");

    private static readonly FrozenSet<string> BrowserWords = FrozenSet.Create(
        StringComparer.Ordinal, "navegador", "browser", "internet", "explorador");

    public static string? DescriptionOf(Process process)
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

    public static string? AppNameInTitle(string title)
    {
        var name = title.Split(TitleSeparators, StringSplitOptions.TrimEntries)[^1];
        return name.Length > 0 ? name : null;
    }

    public static bool IsBrowser(string processName) => Browsers.Contains(processName);

    public static bool MeansBrowser(string query) =>
        TextNormalization.WithoutAccents(query).Split(' ', StringSplitOptions.RemoveEmptyEntries).Any(BrowserWords.Contains);
}
