using System.Text.Json;
using Jarvis.Actions.Applications;
using Jarvis.Actions.Clipboard;
using Jarvis.Actions.Computer;
using Jarvis.Actions.Desktop;
using Jarvis.Actions.Files;
using Jarvis.Actions.Folders;
using Jarvis.Actions.Media;
using Jarvis.Actions.Power;
using Jarvis.Actions.Shell;
using Jarvis.Actions.Updates;
using Jarvis.Actions.Volume;
using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;
using Jarvis.Core.Vision;

namespace Jarvis.Actions.Tests.Fakes;

internal static class ToolRunner
{
    public static Task<string> RunAsync(
        IAssistantTool tool,
        string arguments,
        IUserConfirmation? confirmation = null,
        IVoiceRecorder? voice = null)
    {
        using var json = JsonDocument.Parse(arguments);
        return tool.InvokeAsync(
            json.RootElement.Clone(),
            new ToolContext(confirmation ?? new ScriptedConfirmation(true), voice ?? new ScriptedVoice()),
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

internal sealed class ScriptedVoice(params bool[] heard) : IVoiceRecorder
{
    private readonly Queue<AudioClip?> clips = new(heard.Select(wasHeard => wasHeard ? TestClips.Speech() : null));

    public List<string> Prompts { get; } = [];

    public static ScriptedVoice Saying(params AudioClip?[] clips)
    {
        var voice = new ScriptedVoice();
        foreach (var clip in clips)
            voice.clips.Enqueue(clip);

        return voice;
    }

    public Task<AudioClip?> RecordAsync(string prompt, CancellationToken ct)
    {
        Prompts.Add(prompt);
        return Task.FromResult(clips.TryDequeue(out var clip) ? clip : null);
    }
}

internal static class TestClips
{
    public static AudioClip Speech(double seconds = 2.5, float amplitude = 0.1f)
    {
        var samples = new float[(int)(seconds * AudioFormat.InputSampleRate)];
        for (var index = 0; index < samples.Length; index++)
            samples[index] = amplitude * MathF.Sin(2 * MathF.PI * 220 * index / AudioFormat.InputSampleRate);

        return new AudioClip(samples, AudioFormat.InputSampleRate);
    }

    public static AudioClip Quiet() => Speech(amplitude: 0.001f);
}

internal sealed class RecordingSpeakers(bool available = true, string? enrollmentError = null, bool enrolled = false) : ISpeakerVerifier
{
    public IReadOnlyList<AudioClip>? Enrolled { get; private set; }

    public EnrollmentMode? Mode { get; private set; }

    public bool IsAvailable => available;

    public bool IsEnrolled => enrolled || Enrolled is not null;

    public SpeakerMatch Identify(AudioClip speech) => IsEnrolled ? SpeakerMatch.Owner : SpeakerMatch.Unknown;

    public Task<EnrollmentResult> EnrollAsync(IReadOnlyList<AudioClip> samples, EnrollmentMode mode, CancellationToken ct)
    {
        if (enrollmentError is not null)
            throw new InvalidOperationException(enrollmentError);

        Enrolled = samples;
        Mode = mode;
        return Task.FromResult(new EnrollmentResult(samples.Count, 0, samples.Count));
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

internal sealed class FakePackageManager(params PackageUpdate[] updates) : IPackageManager
{
    public List<PackageUpdate?> Upgraded { get; } = [];

    public Task<IReadOnlyList<PackageUpdate>> ListUpdatesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<PackageUpdate>>(updates);

    public void StartUpgrade(PackageUpdate? package) => Upgraded.Add(package);
}

internal static class TestWindows
{
    public static DesktopWindow Of(string app, string process, string title) =>
        new(process.Length, title, app, process, [process, app, title]);
}

internal sealed class FakeDesktop(params DesktopWindow[] windows) : IDesktop
{
    private AppSnapshot? snapshot;

    public List<UiElement> Elements { get; } = [];

    public List<string> Actions { get; } = [];

    public UiElement? Focused { get; set; }

    public bool PlayPressed { get; set; } = true;

    public byte[] Screenshot { get; } = [1, 2, 3];

    public DesktopWindow? Target => snapshot?.Window;

    public UiElement? Element(int id) => snapshot?.Elements.FirstOrDefault(element => element.Id == id);

    public Task<IReadOnlyList<DesktopWindow>> ListWindowsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DesktopWindow>>(windows);

    public Task<DesktopWindow?> FindWindowAsync(string app, CancellationToken ct) =>
        Task.FromResult(AppNameMatcher.FindAllBest(app, windows, window => window.Names).FirstOrDefault());

    public Task<AppSnapshot> InspectAsync(DesktopWindow window, string? filter, CancellationToken ct)
    {
        Actions.Add($"read {window.App}");
        snapshot = new AppSnapshot(window, [.. Elements], 0);
        return Task.FromResult(snapshot);
    }

    public Task<UiElement?> FocusedAsync(CancellationToken ct) => Task.FromResult(Focused);

    public Task ClickAsync(int id, ClickKind kind, CancellationToken ct) => Record($"click {id} {kind}");

    public Task TypeAsync(int? id, string text, bool replace, bool submit, CancellationToken ct) =>
        Record($"type {id} {text}{(replace ? " replacing" : string.Empty)}{(submit ? " enter" : string.Empty)}");

    public Task PressAsync(IReadOnlyList<KeyChord> chords, CancellationToken ct) => Record($"press {string.Join(' ', chords)}");

    public Task ScrollAsync(int? id, ScrollDirection direction, int times, CancellationToken ct) => Record($"scroll {id} {direction} {times}");

    public async Task<byte[]> CaptureAsync(DesktopWindow? window, CancellationToken ct)
    {
        await Record($"capture {window?.App}");
        return Screenshot;
    }

    public async Task<bool> PressPlayAsync(DesktopWindow window, TimeSpan timeout, CancellationToken ct)
    {
        await Record($"play {window.App}");
        return PlayPressed;
    }

    private Task Record(string action)
    {
        Actions.Add(action);
        return Task.CompletedTask;
    }
}

internal sealed class FakeVision(string answer) : IVisionModel
{
    public List<string> Questions { get; } = [];

    public List<ImageKind> Kinds { get; } = [];

    public Task<string> DescribeAsync(ReadOnlyMemory<byte> image, ImageKind kind, string question, CancellationToken ct)
    {
        Questions.Add($"{image.Length} bytes: {question}");
        Kinds.Add(kind);
        return Task.FromResult(answer);
    }
}

internal sealed class FakeVideoSearch(Uri? found) : IVideoSearch
{
    public List<string> Searches { get; } = [];

    public Task<Uri?> FindAsync(string query, bool playlist, CancellationToken ct)
    {
        Searches.Add($"{query}{(playlist ? " (playlist)" : string.Empty)}");
        return Task.FromResult(found);
    }
}

internal static class TestDesktopOptions
{
    public static DesktopGuard Guard(params string[] protectedApps) =>
        new(Microsoft.Extensions.Options.Options.Create(new DesktopOptions { ProtectedApps = protectedApps }));
}

internal sealed class FakeComputerInfo : IComputerInfo
{
    private const ulong Gigabyte = 1024UL * 1024 * 1024;

    public Task<ProcessorStatus> ReadProcessorAsync(CancellationToken ct) => Task.FromResult(new ProcessorStatus("Ryzen", 32, 12));

    public MemoryStatus ReadMemory() => new(32 * Gigabyte, 16 * Gigabyte);

    public IReadOnlyList<DiskStatus> ReadDisks() => [new DiskStatus("C:", string.Empty, 1000 * Gigabyte, 400 * Gigabyte, Removable: false)];

    public Task<IReadOnlyList<GraphicsStatus>> ReadGraphicsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<GraphicsStatus>>([new GraphicsStatus("RTX", 5, 2 * Gigabyte, 16 * Gigabyte, 40)]);

    public IReadOnlyList<NetworkStatus> ReadNetworks() => [new NetworkStatus("Ethernet", "Ethernet", 1_000_000_000, ["192.168.1.10"])];

    public BatteryStatus? ReadBattery() => null;

    public SystemStatus ReadSystem() => new("Windows 11 Pro", "26H2", 26300, "DESKTOP", TimeSpan.FromHours(3));

    public Task<IReadOnlyList<ProcessUsage>> ReadProcessesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ProcessUsage>>([new ProcessUsage("chrome", 10, 20, 3 * Gigabyte)]);
}

internal sealed class FakeFileFinder(params FoundFile[] files) : IFileFinder
{
    public Task<FileSearch> FindAsync(string query, FileKind kind, PersonalFolder? folder, CancellationToken ct) =>
        Task.FromResult(new FileSearch(files, Complete: true));
}

internal sealed class FakeRecycleBin : IRecycleBin
{
    public List<string> Recycled { get; } = [];

    public bool Supported { get; set; } = true;

    public bool CanRecycle(string path) => Supported;

    public Task<bool> RecycleAsync(string path, CancellationToken ct)
    {
        Recycled.Add(path);
        return Task.FromResult(true);
    }
}

internal sealed class FakeShutdownRisks : IShutdownRisks
{
    public List<ShutdownRisk> Found { get; } = [];

    public Task<IReadOnlyList<ShutdownRisk>> FindAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ShutdownRisk>>(Found);
}

internal sealed class FakeClipboard(string? text = null) : IClipboard
{
    public string? Text { get; private set; } = text;

    public Task<string?> ReadTextAsync(CancellationToken ct) => Task.FromResult(Text);

    public Task WriteTextAsync(string text, CancellationToken ct)
    {
        Text = text;
        return Task.CompletedTask;
    }
}
