using System.Collections.Frozen;
using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using Jarvis.Actions.Applications;

namespace Jarvis.Actions.Desktop;

internal sealed partial class FlaUiDesktop
{
    private const string FrameHost = "ApplicationFrameHost";

    private static readonly FrozenSet<string> IgnoredClasses = FrozenSet.Create(
        StringComparer.Ordinal, "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Progman", "WorkerW", "CEF-OSC-WIDGET");

    private static readonly string[] ChromiumClasses = ["Chrome_WidgetWin", "CefBrowserWindow"];

    private List<DesktopWindow> Windows()
    {
        var uia = automation.Value;
        var element = uia.PropertyLibrary.Element;
        var cache = NewCacheRequest();
        cache.Add(element.Name);
        cache.Add(element.ProcessId);
        cache.Add(element.NativeWindowHandle);
        cache.Add(element.ClassName);

        var desktop = uia.GetDesktop();
        Dictionary<int, ProcessNames?> processes = [];
        using (cache.Activate())
        {
            return [.. desktop.FindAllChildren().Select(child => DescribeWindow(child, processes)).OfType<DesktopWindow>()];
        }
    }

    private static DesktopWindow? DescribeWindow(AutomationElement element, Dictionary<int, ProcessNames?> processes)
    {
        var properties = element.Properties;
        var title = properties.Name.ValueOrDefault ?? string.Empty;
        var handle = properties.NativeWindowHandle.ValueOrDefault;
        var processId = properties.ProcessId.ValueOrDefault;
        var className = properties.ClassName.ValueOrDefault ?? string.Empty;
        if (title.Length == 0 || handle == 0 || processId == Environment.ProcessId || IgnoredClasses.Contains(className))
            return null;

        if (!processes.TryGetValue(processId, out var process))
            processes[processId] = process = NamesOf(processId);

        if (process is null)
            return null;

        var titleApp = AppNames.AppNameInTitle(title);
        var app = process.Name == FrameHost ? title : process.Description ?? titleApp ?? process.Name;
        string[] names = [.. new[] { process.Name, process.Description, titleApp, title }.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
        return new DesktopWindow(handle, title, app, process.Name, names)
        {
            WakesAccessibilityLazily = ChromiumClasses.Any(prefix => className.StartsWith(prefix, StringComparison.Ordinal)),
        };
    }

    private static ProcessNames? NamesOf(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return new ProcessNames(process.ProcessName, process.ProcessName == FrameHost ? null : AppNames.DescriptionOf(process));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private sealed record ProcessNames(string Name, string? Description);
}
