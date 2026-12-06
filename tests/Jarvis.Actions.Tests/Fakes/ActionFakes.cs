using System.Text.Json;
using Jarvis.Actions.Applications;
using Jarvis.Actions.Power;
using Jarvis.Actions.Shell;
using Jarvis.Actions.Volume;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Tests.Fakes;

internal static class ToolRunner
{
    public static Task<string> RunAsync(IAssistantTool tool, string arguments, IUserConfirmation? confirmation = null)
    {
        using var json = JsonDocument.Parse(arguments);
        return tool.InvokeAsync(
            json.RootElement.Clone(),
            new ToolContext(confirmation ?? new ScriptedConfirmation(true)),
            TestContext.Current.CancellationToken);
    }
}

internal sealed class ScriptedConfirmation(bool answer) : IUserConfirmation
{
    public List<string> Questions { get; } = [];

    public Task<bool> ConfirmAsync(string question, CancellationToken ct)
    {
        Questions.Add(question);
        return Task.FromResult(answer);
    }
}

internal sealed class FakeVolume(int level, bool muted = false) : ISystemVolume
{
    public int Level { get; private set; } = level;

    public bool IsMuted { get; private set; } = muted;

    public VolumeState Read() => new(Level, IsMuted);

    public void SetLevel(int percent) => Level = percent;

    public void SetMuted(bool muted) => IsMuted = muted;
}

internal sealed class RecordingShell : IShellLauncher
{
    public List<string> Opened { get; } = [];

    public void Open(string target) => Opened.Add(target);
}

internal sealed class FakeCatalog(params string[] names) : IAppCatalog
{
    public Task<IReadOnlyList<InstalledApp>> GetAppsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<InstalledApp>>([.. names.Select(name => new InstalledApp(name, $"{name}.Id"))]);
}

internal sealed class FakeRunningApps(params RunningApp[] apps) : IRunningApps
{
    public List<int> Closed { get; } = [];

    public IReadOnlyList<RunningApp> List() => apps;

    public bool Close(int processId)
    {
        Closed.Add(processId);
        return true;
    }
}

internal sealed class RecordingPowerControl : IPowerControl
{
    public List<string> Calls { get; } = [];

    public bool HasPending { get; set; }

    public Task<bool> ShutdownAsync(TimeSpan delay, CancellationToken ct) => Record($"shutdown {delay.TotalSeconds}");

    public Task<bool> RestartAsync(TimeSpan delay, CancellationToken ct) => Record($"restart {delay.TotalSeconds}");

    public void Sleep(TimeSpan delay) => Calls.Add($"sleep {delay.TotalSeconds}");

    public Task<bool> CancelPendingAsync(CancellationToken ct)
    {
        Calls.Add("cancel");
        return Task.FromResult(HasPending);
    }

    public bool Lock()
    {
        Calls.Add("lock");
        return true;
    }

    private Task<bool> Record(string call)
    {
        Calls.Add(call);
        return Task.FromResult(true);
    }
}
