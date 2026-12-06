using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace Jarvis.Actions.Power;

internal sealed partial class WindowsPowerControl(TimeProvider timeProvider, ILogger<WindowsPowerControl> logger)
    : IPowerControl, IDisposable
{
    private CancellationTokenSource? pendingSleep;

    public Task<bool> ShutdownAsync(TimeSpan delay, CancellationToken ct) => RunShutdownAsync(["/s", "/t", SecondsOf(delay)], ct);

    public Task<bool> RestartAsync(TimeSpan delay, CancellationToken ct) => RunShutdownAsync(["/r", "/t", SecondsOf(delay)], ct);

    public void Sleep(TimeSpan delay)
    {
        var pending = new CancellationTokenSource();
        CancelAndDispose(Interlocked.Exchange(ref pendingSleep, pending));
        _ = SleepAfterAsync(delay, pending);
    }

    public async Task<bool> CancelPendingAsync(CancellationToken ct)
    {
        var sleepCancelled = CancelAndDispose(Interlocked.Exchange(ref pendingSleep, null));
        var shutdownAborted = await RunShutdownAsync(["/a"], ct);
        return sleepCancelled || shutdownAborted;
    }

    public bool Lock() => LockWorkStation();

    public void Dispose() => CancelAndDispose(Interlocked.Exchange(ref pendingSleep, null));

    private async Task SleepAfterAsync(TimeSpan delay, CancellationTokenSource pending)
    {
        try
        {
            await Task.Delay(delay, timeProvider, pending.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (Interlocked.CompareExchange(ref pendingSleep, null, pending) != pending)
            return;

        pending.Dispose();
        if (!SetSuspendState(hibernate: false, force: false, wakeUpEventsDisabled: false))
            LogSleepFailed(Marshal.GetLastPInvokeError());
    }

    private async Task<bool> RunShutdownAsync(string[] arguments, CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo("shutdown.exe") { CreateNoWindow = true, UseShellExecute = false };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start shutdown.exe.");
        await process.WaitForExitAsync(ct);
        if (process.ExitCode != 0)
            LogShutdownExited(string.Join(' ', arguments), process.ExitCode);

        return process.ExitCode == 0;
    }

    private static bool CancelAndDispose(CancellationTokenSource? source)
    {
        if (source is null)
            return false;

        source.Cancel();
        source.Dispose();
        return true;
    }

    private static string SecondsOf(TimeSpan delay) =>
        ((int)Math.Ceiling(delay.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

    [LoggerMessage(Level = LogLevel.Information, Message = "shutdown.exe {Arguments} exited with code {ExitCode}")]
    private partial void LogShutdownExited(string arguments, int exitCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Windows refused to sleep (error {ErrorCode})")]
    private partial void LogSleepFailed(int errorCode);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LockWorkStation();

    [LibraryImport("powrprof.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool SetSuspendState(
        [MarshalAs(UnmanagedType.U1)] bool hibernate,
        [MarshalAs(UnmanagedType.U1)] bool force,
        [MarshalAs(UnmanagedType.U1)] bool wakeUpEventsDisabled);
}
