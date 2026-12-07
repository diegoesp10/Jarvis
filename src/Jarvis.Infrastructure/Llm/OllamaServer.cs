using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace Jarvis.Infrastructure.Llm;

internal sealed partial class OllamaServer(
    IOllamaApiClient client,
    IOptions<OllamaOptions> options,
    TimeProvider timeProvider,
    ILogger<OllamaServer> logger) : IDisposable
{
    private const string ExecutableName = "ollama.exe";
    private const string HostVariable = "OLLAMA_HOST";

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private readonly OllamaOptions settings = options.Value;
    private readonly SemaphoreSlim starting = new(1, 1);

    public async Task EnsureRunningAsync(CancellationToken ct)
    {
        if (await IsRunningAsync(ct))
            return;

        await starting.WaitAsync(ct);
        try
        {
            if (!await IsRunningAsync(ct))
                await StartAsync(ct);
        }
        finally
        {
            starting.Release();
        }
    }

    public void Dispose() => starting.Dispose();

    private async Task StartAsync(CancellationToken ct)
    {
        if (!settings.Endpoint.IsLoopback)
            throw new InvalidOperationException($"Ollama is not answering at {settings.Endpoint}, and Jarvis can only start it on this PC.");

        var executable = Candidates().FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("Ollama is not running and ollama.exe was not found. Install Ollama or set Jarvis:Ollama:ExecutablePath.");

        LogStarting(executable);
        var started = timeProvider.GetTimestamp();
        using (Process.Start(ServeCommand(executable)))
        {
        }

        while (!await IsRunningAsync(ct))
        {
            if (timeProvider.GetElapsedTime(started) > settings.StartupTimeout)
                throw new TimeoutException($"Ollama was started but did not answer within {settings.StartupTimeout.TotalSeconds:0} s.");

            await Task.Delay(PollInterval, timeProvider, ct);
        }

        LogStarted((long)timeProvider.GetElapsedTime(started).TotalMilliseconds);
    }

    private ProcessStartInfo ServeCommand(string executable)
    {
        var command = new ProcessStartInfo(executable, "serve")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(HostVariable)))
            command.Environment[HostVariable] = settings.Endpoint.Authority;

        return command;
    }

    private IEnumerable<string> Candidates()
    {
        if (!string.IsNullOrWhiteSpace(settings.ExecutablePath))
            yield return settings.ExecutablePath;

        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", ExecutableName);
        yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ollama", ExecutableName);

        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var folder in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            yield return Path.Combine(folder, ExecutableName);
    }

    private async Task<bool> IsRunningAsync(CancellationToken ct)
    {
        try
        {
            return await client.IsRunningAsync(ct);
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Ollama is not running; starting {Executable} serve")]
    private partial void LogStarting(string executable);

    [LoggerMessage(Level = LogLevel.Information, Message = "Ollama is up after {ElapsedMs} ms")]
    private partial void LogStarted(long elapsedMs);
}
