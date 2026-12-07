namespace Jarvis.Actions.Computer;

internal sealed record ProcessorStatus(string Name, int Threads, double UsagePercent);

internal sealed record MemoryStatus(ulong TotalBytes, ulong AvailableBytes)
{
    public ulong UsedBytes => TotalBytes - Math.Min(AvailableBytes, TotalBytes);

    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * UsedBytes / TotalBytes;
}

internal sealed record DiskStatus(string Name, string Label, ulong TotalBytes, ulong FreeBytes, bool Removable)
{
    public double UsedPercent => TotalBytes == 0 ? 0 : 100.0 * (TotalBytes - Math.Min(FreeBytes, TotalBytes)) / TotalBytes;
}

internal sealed record GraphicsStatus(string Name, double? UsagePercent = null, ulong? UsedBytes = null, ulong? TotalBytes = null, int? Temperature = null);

internal sealed record NetworkStatus(string Name, string Kind, long SpeedBitsPerSecond, IReadOnlyList<string> Addresses);

internal sealed record BatteryStatus(int? Percent, bool PluggedIn, bool Charging, TimeSpan? Remaining);

internal sealed record SystemStatus(string Edition, string Version, int Build, string MachineName, TimeSpan Uptime);

internal sealed record ProcessUsage(string Name, int Instances, double ProcessorPercent, ulong MemoryBytes);
