using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Jarvis.Actions.Updates;

internal sealed partial class WingetPackageManager(ILogger<WingetPackageManager> logger) : IPackageManager
{
    private static readonly TimeSpan ListTimeout = TimeSpan.FromMinutes(2);

    public async Task<IReadOnlyList<PackageUpdate>> ListUpdatesAsync(CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo("winget")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var argument in (string[])["upgrade", "--include-unknown", "--accept-source-agreements", "--disable-interactivity"])
            startInfo.ArgumentList.Add(argument);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ListTimeout);
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start winget.");
        try
        {
            var output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return ParseOrFail(output, process.ExitCode);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    public void StartUpgrade(PackageUpdate? package)
    {
        var target = package is null ? "--all --include-unknown" : $"--id {SafeId(package.Id)} --exact";
        var command = $"/k winget upgrade {target} --accept-source-agreements --accept-package-agreements";
        using var process = Process.Start(new ProcessStartInfo("cmd.exe", command) { UseShellExecute = true });
        LogUpgradeStarted(package?.Id ?? "all");
    }

    private IReadOnlyList<PackageUpdate> ParseOrFail(string output, int exitCode)
    {
        var updates = WingetTable.Parse(output);
        if (exitCode == 0 || updates.Count > 0)
            return updates;

        var reason = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
        LogListFailed(exitCode, reason);
        throw new InvalidOperationException($"winget could not list the updates: {reason ?? $"exit code {exitCode}"}");
    }

    private static string SafeId(string id) =>
        PackageId().IsMatch(id) ? id : throw new ArgumentException($"'{id}' is not a valid winget package id.", nameof(id));

    [GeneratedRegex(@"^[\w.+-]+$")]
    private static partial Regex PackageId();

    [LoggerMessage(Level = LogLevel.Information, Message = "Started winget upgrade of {Target}")]
    private partial void LogUpgradeStarted(string target);

    [LoggerMessage(Level = LogLevel.Warning, Message = "winget upgrade exited with code {ExitCode}: {Reason}")]
    private partial void LogListFailed(int exitCode, string? reason);
}
