using System.Globalization;

namespace Jarvis.Actions.Computer;

internal static class ComputerReport
{
    public const int TopProcesses = 5;

    private const double Tebibyte = 1024d * 1024 * 1024 * 1024;
    private const double Gibibyte = 1024d * 1024 * 1024;
    private const double Mebibyte = 1024d * 1024;

    public static string Processor(ProcessorStatus processor) =>
        Invariant($"Processor: {processor.Name}, {processor.Threads} threads, {Percent(processor.UsagePercent)} busy right now.");

    public static string Memory(MemoryStatus memory) =>
        $"Memory: {Size(memory.UsedBytes)} of {Size(memory.TotalBytes)} in use ({Percent(memory.UsedPercent)}), {Size(memory.AvailableBytes)} free.";

    public static string Disks(IReadOnlyList<DiskStatus> disks) =>
        disks.Count == 0 ? "Disks: none are ready." : $"Disks: {string.Join("; ", disks.Select(Disk))}.";

    public static string Graphics(IReadOnlyList<GraphicsStatus> cards) =>
        cards.Count == 0 ? "Graphics card: no details available." : $"Graphics card: {string.Join("; ", cards.Select(Card))}.";

    public static string Network(IReadOnlyList<NetworkStatus> networks) =>
        networks.Count == 0 ? "Network: not connected to any network." : $"Network: {string.Join("; ", networks.Select(Connection))}.";

    public static string Battery(BatteryStatus? battery) =>
        battery is null ? "Battery: this computer has no battery; it runs on mains power." : $"Battery: {Charge(battery)}.";

    public static string System(SystemStatus system) =>
        Invariant($"System: {system.Edition} {system.Version} (build {system.Build}), computer name {system.MachineName}, switched on for {Duration(system.Uptime)}.");

    public static string Processes(IReadOnlyList<ProcessUsage> processes)
    {
        var busiest = processes.Where(process => process.ProcessorPercent >= 0.5).OrderByDescending(process => process.ProcessorPercent).Take(TopProcesses);
        var heaviest = processes.OrderByDescending(process => process.MemoryBytes).Take(TopProcesses);
        var processor = string.Join(", ", busiest.Select(process => $"{Name(process)} {Percent(process.ProcessorPercent)}"));
        var memory = string.Join(", ", heaviest.Select(process => $"{Name(process)} {Size(process.MemoryBytes)}"));
        return $"Using the most processor: {(processor.Length > 0 ? processor : "nothing, the processor is idle")}. Using the most memory: {memory}.";
    }

    private static string Disk(DiskStatus disk)
    {
        var label = disk.Label.Length > 0 ? $" ({disk.Label})" : string.Empty;
        var removable = disk.Removable ? ", removable" : string.Empty;
        return $"{disk.Name}{label} {Size(disk.FreeBytes)} free of {Size(disk.TotalBytes)} ({Percent(disk.UsedPercent)} used){removable}";
    }

    private static string Card(GraphicsStatus card)
    {
        List<string> details = [];
        if (card.UsagePercent is { } usage)
            details.Add($"{Percent(usage)} busy");

        if (card.UsedBytes is { } used && card.TotalBytes is { } total)
            details.Add($"{Size(used)} of {Size(total)} video memory in use");

        if (card.Temperature is { } temperature)
            details.Add(Invariant($"{temperature} °C"));

        return details.Count == 0 ? card.Name : $"{card.Name}, {string.Join(", ", details)}";
    }

    private static string Connection(NetworkStatus network)
    {
        var speed = network.SpeedBitsPerSecond >= 1_000_000_000
            ? Invariant($"{network.SpeedBitsPerSecond / 1e9:0.#} Gbps")
            : Invariant($"{network.SpeedBitsPerSecond / 1e6:0} Mbps");
        var addresses = network.Addresses.Count > 0 ? $", address {string.Join(", ", network.Addresses)}" : string.Empty;
        return $"{network.Kind} \"{network.Name}\" at {speed}{addresses}";
    }

    private static string Charge(BatteryStatus battery)
    {
        var level = battery.Percent is { } percent ? Invariant($"{percent} %") : "unknown charge";
        var power = battery.Charging ? "charging" : battery.PluggedIn ? "plugged in" : "on battery";
        var remaining = battery.Remaining is { } left && !battery.PluggedIn ? $", about {Duration(left)} left" : string.Empty;
        return $"{level}, {power}{remaining}";
    }

    private static string Name(ProcessUsage process) =>
        process.Instances > 1 ? Invariant($"{process.Name} ({process.Instances} processes)") : process.Name;

    private static string Size(ulong bytes) => bytes switch
    {
        >= (ulong)Tebibyte => Invariant($"{bytes / Tebibyte:0.##} TB"),
        >= (ulong)(100 * Gibibyte) => Invariant($"{bytes / Gibibyte:0} GB"),
        >= (ulong)Gibibyte => Invariant($"{bytes / Gibibyte:0.#} GB"),
        _ => Invariant($"{bytes / Mebibyte:0} MB"),
    };

    private static string Percent(double value) => Invariant($"{value:0} %");

    private static string Duration(TimeSpan span) => span switch
    {
        { TotalDays: >= 1 } => $"{Count((int)span.TotalDays, "day")} and {Count(span.Hours, "hour")}",
        { TotalHours: >= 1 } => $"{Count((int)span.TotalHours, "hour")} and {Count(span.Minutes, "minute")}",
        _ => Count(Math.Max(1, (int)span.TotalMinutes), "minute"),
    };

    private static string Count(int amount, string unit) => Invariant($"{amount} {unit}{(amount == 1 ? string.Empty : "s")}");

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
