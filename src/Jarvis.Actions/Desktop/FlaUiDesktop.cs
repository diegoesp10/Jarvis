using System.Drawing;
using System.Runtime.InteropServices;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.Core.Exceptions;
using FlaUI.UIA3;
using Jarvis.Actions.Applications;
using Microsoft.Extensions.Logging;

namespace Jarvis.Actions.Desktop;

internal sealed partial class FlaUiDesktop(ILogger<FlaUiDesktop> logger) : IDesktop, IDisposable
{
    private static readonly TimeSpan ResponseTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan FocusSettle = TimeSpan.FromMilliseconds(150);

    private readonly Lazy<UIA3Automation> automation = new(() => new UIA3Automation());
    private readonly SemaphoreSlim gate = new(1, 1);
    private volatile Snapshot? current;

    public DesktopWindow? Target => current?.Window;

    public UiElement? Element(int id) => current is { } snapshot && IsIn(snapshot, id) ? snapshot.Found[id - 1].Info : null;

    public Task<IReadOnlyList<DesktopWindow>> ListWindowsAsync(CancellationToken ct) =>
        RunAsync(() => Task.FromResult<IReadOnlyList<DesktopWindow>>(Windows()), ct);

    public Task<DesktopWindow?> FindWindowAsync(string app, CancellationToken ct) =>
        RunAsync(() => Task.FromResult(FindWindow(app)), ct);

    public void Dispose()
    {
        if (automation.IsValueCreated)
            automation.Value.Dispose();

        gate.Dispose();
    }

    private DesktopWindow? FindWindow(string app)
    {
        var windows = Windows();
        if (AppNames.MeansBrowser(app) && windows.FirstOrDefault(window => AppNames.IsBrowser(window.ProcessName)) is { } browser)
            return browser;

        return AppNameMatcher.FindAllBest(app, windows, window => window.Names).FirstOrDefault();
    }

    private AutomationElement RootOf(DesktopWindow window)
    {
        try
        {
            return automation.Value.FromHandle(window.Handle);
        }
        catch (Exception ex) when (ex is COMException or FlaUIException or ArgumentException)
        {
            throw new DesktopException($"The window \"{window.Title}\" is no longer open.");
        }
    }

    private static async Task BringToFrontAsync(DesktopWindow window, CancellationToken ct)
    {
        ForegroundWindow.Bring(window.Handle);
        await Task.Delay(FocusSettle, ct);
    }

    private static async Task EnsureInFrontAsync(DesktopWindow window, CancellationToken ct)
    {
        await BringToFrontAsync(window, ct);
        if (!ForegroundWindow.IsActive(window.Handle))
            throw new DesktopException($"Windows did not let Jarvis bring {window.App} to the front, so nothing was typed or pressed. Ask Diego to click on it once.");
    }

    private static async Task RespondAsync(Action action, CancellationToken ct) =>
        await Task.Run(action, ct).WaitAsync(ResponseTimeout, ct);

    private (Snapshot Snapshot, Found Found) Resolve(int id) =>
        current is { } snapshot && IsIn(snapshot, id)
            ? (snapshot, snapshot.Found[id - 1])
            : throw new DesktopException($"There is no element {id}. Read the app again to get fresh numbers.");

    private DesktopWindow RequireTarget() =>
        Target ?? throw new DesktopException("No app is being controlled yet. Read the app first with read_app.");

    private static CacheRequest NewCacheRequest() =>
        new() { TreeScope = TreeScope.Element, TreeFilter = TrueCondition.Default, AutomationElementMode = AutomationElementMode.Full };

    private static bool IsIn(Snapshot snapshot, int id) => id >= 1 && id <= snapshot.Found.Count;

    private async Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            return await Task.Run(work, ct);
        }
        catch (TimeoutException ex)
        {
            LogDesktopFailed(ex);
            throw new DesktopException("The app did not respond in time; it may be showing a dialog. Read the app again.");
        }
        catch (Exception ex) when (ex is COMException or FlaUIException)
        {
            LogDesktopFailed(ex);
            throw new DesktopException("That part of the app is no longer available or visible. Read the app again.");
        }
        finally
        {
            gate.Release();
        }
    }

    private Task RunAsync(Func<Task> work, CancellationToken ct) =>
        RunAsync(async () =>
        {
            await work();
            return true;
        }, ct);

    [LoggerMessage(Level = LogLevel.Warning, Message = "UI automation failed")]
    private partial void LogDesktopFailed(Exception exception);

    private sealed record Snapshot(DesktopWindow Window, IReadOnlyList<Found> Found);

    private sealed record Found(AutomationElement Element, UiElement Info, Rectangle Bounds);
}
