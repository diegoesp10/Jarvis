namespace Jarvis.Actions.Computer;

internal interface IComputerInfo
{
    Task<ProcessorStatus> ReadProcessorAsync(CancellationToken ct);

    MemoryStatus ReadMemory();

    IReadOnlyList<DiskStatus> ReadDisks();

    Task<IReadOnlyList<GraphicsStatus>> ReadGraphicsAsync(CancellationToken ct);

    IReadOnlyList<NetworkStatus> ReadNetworks();

    BatteryStatus? ReadBattery();

    SystemStatus ReadSystem();

    Task<IReadOnlyList<ProcessUsage>> ReadProcessesAsync(CancellationToken ct);
}
