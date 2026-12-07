using System.ComponentModel;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Jarvis.Actions.Computer;

internal sealed partial class WindowsComputerInfo(TimeProvider timeProvider) : IComputerInfo
{
    private const byte NoSystemBattery = 128;
    private const byte UnknownStatus = 255;
    private const string DisplayAdapters = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

    private static readonly TimeSpan SampleWindow = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan ToolTimeout = TimeSpan.FromSeconds(5);

    public async Task<ProcessorStatus> ReadProcessorAsync(CancellationToken ct)
    {
        var before = ReadSystemTimes();
        await Task.Delay(SampleWindow, timeProvider, ct);
        var after = ReadSystemTimes();

        var busy = (after.Kernel - before.Kernel) + (after.User - before.User);
        var idle = after.Idle - before.Idle;
        var usage = busy <= 0 ? 0 : Math.Clamp(100.0 * (busy - idle) / busy, 0, 100);
        return new ProcessorStatus(ProcessorName(), Environment.ProcessorCount, usage);
    }

    public MemoryStatus ReadMemory()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status))
            throw new Win32Exception(Marshal.GetLastPInvokeError());

        return new MemoryStatus(status.TotalPhysical, status.AvailablePhysical);
    }

    public IReadOnlyList<DiskStatus> ReadDisks() =>
    [
        .. DriveInfo.GetDrives()
            .Where(drive => drive is { IsReady: true, DriveType: DriveType.Fixed or DriveType.Removable })
            .Select(drive => new DiskStatus(
                drive.Name.TrimEnd('\\'),
                drive.VolumeLabel,
                (ulong)drive.TotalSize,
                (ulong)drive.AvailableFreeSpace,
                drive.DriveType == DriveType.Removable)),
    ];

    public async Task<IReadOnlyList<GraphicsStatus>> ReadGraphicsAsync(CancellationToken ct)
    {
        try
        {
            var cards = NvidiaSmi.Parse(await RunAsync("nvidia-smi", NvidiaSmi.Arguments, ct));
            if (cards.Count > 0)
                return cards;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or TimeoutException)
        {
        }

        return [.. DisplayAdapterNames().Select(name => new GraphicsStatus(name))];
    }

    public IReadOnlyList<NetworkStatus> ReadNetworks() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up
                && adapter.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                && adapter.GetIPProperties().GatewayAddresses.Count > 0)
            .Select(adapter => new NetworkStatus(
                adapter.Name,
                adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : adapter.NetworkInterfaceType.ToString(),
                adapter.Speed,
                [.. adapter.GetIPProperties().UnicastAddresses
                    .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
                    .Select(address => address.Address.ToString())])),
    ];

    public BatteryStatus? ReadBattery()
    {
        if (!GetSystemPowerStatus(out var status) || status.BatteryFlag is NoSystemBattery or UnknownStatus)
            return null;

        return new BatteryStatus(
            status.BatteryLifePercent == UnknownStatus ? null : status.BatteryLifePercent,
            status.AcLineStatus == 1,
            (status.BatteryFlag & 8) != 0,
            status.BatteryLifeTime > 0 ? TimeSpan.FromSeconds(status.BatteryLifeTime) : null);
    }

    public SystemStatus ReadSystem()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var build = int.TryParse(key?.GetValue("CurrentBuildNumber") as string, out var number) ? number : Environment.OSVersion.Version.Build;
        var product = key?.GetValue("ProductName") as string ?? "Windows";
        var version = key?.GetValue("DisplayVersion") as string ?? string.Empty;
        return new SystemStatus(
            WindowsEdition.Normalize(product, build),
            version,
            build,
            Environment.MachineName,
            TimeSpan.FromMilliseconds(Environment.TickCount64));
    }

    public async Task<IReadOnlyList<ProcessUsage>> ReadProcessesAsync(CancellationToken ct)
    {
        var before = ProcessorTimes();
        var started = timeProvider.GetTimestamp();
        await Task.Delay(SampleWindow, timeProvider, ct);
        var elapsed = timeProvider.GetElapsedTime(started).TotalMilliseconds * Environment.ProcessorCount;

        Dictionary<string, ProcessUsage> usage = new(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.Id == 0 || TryRead(process) is not { } sample)
                    continue;

                var previous = before.GetValueOrDefault(process.Id, sample.Processor);
                var percent = elapsed <= 0 ? 0 : 100.0 * (sample.Processor - previous).TotalMilliseconds / elapsed;
                usage[process.ProcessName] = usage.TryGetValue(process.ProcessName, out var total)
                    ? total with { Instances = total.Instances + 1, ProcessorPercent = total.ProcessorPercent + percent, MemoryBytes = total.MemoryBytes + sample.Memory }
                    : new ProcessUsage(process.ProcessName, 1, percent, sample.Memory);
            }
        }

        return [.. usage.Values];
    }

    private static Dictionary<int, TimeSpan> ProcessorTimes()
    {
        Dictionary<int, TimeSpan> times = [];
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (TryRead(process) is { } sample)
                    times[process.Id] = sample.Processor;
            }
        }

        return times;
    }

    private static ProcessSample? TryRead(Process process)
    {
        try
        {
            return new ProcessSample(process.TotalProcessorTime, (ulong)process.WorkingSet64);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    private static string ProcessorName()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        return (key?.GetValue("ProcessorNameString") as string)?.Trim() ?? "unknown processor";
    }

    private static IEnumerable<string> DisplayAdapterNames()
    {
        using var adapters = Registry.LocalMachine.OpenSubKey(DisplayAdapters);
        if (adapters is null)
            return [];

        return adapters.GetSubKeyNames()
            .Where(name => name.All(char.IsAsciiDigit))
            .Select(name =>
            {
                using var adapter = adapters.OpenSubKey(name);
                return adapter?.GetValue("DriverDesc") as string;
            })
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static async Task<string> RunAsync(string fileName, IEnumerable<string> arguments, CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo(fileName) { RedirectStandardOutput = true, CreateNoWindow = true, UseShellExecute = false };
        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException($"{fileName} did not start.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ToolTimeout);
        try
        {
            var output = await process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            return output;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{fileName} did not answer within {ToolTimeout.TotalSeconds:0} seconds.");
        }
    }

    private static SystemTimes ReadSystemTimes() =>
        GetSystemTimes(out var idle, out var kernel, out var user)
            ? new SystemTimes(idle, kernel, user)
            : throw new Win32Exception(Marshal.GetLastPInvokeError());

    private readonly record struct SystemTimes(long Idle, long Kernel, long User);

    private readonly record struct ProcessSample(TimeSpan Processor, ulong Memory);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public int BatteryLifeTime;
        public int BatteryFullLifeTime;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemTimes(out long idleTime, out long kernelTime, out long userTime);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetSystemPowerStatus(out SystemPowerStatus status);
}
