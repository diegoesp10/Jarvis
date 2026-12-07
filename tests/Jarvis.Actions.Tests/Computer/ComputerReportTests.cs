using Jarvis.Actions.Computer;

namespace Jarvis.Actions.Tests.Computer;

public sealed class ComputerReportTests
{
    private const ulong Gigabyte = 1024UL * 1024 * 1024;

    [Fact]
    public void Describes_memory_in_use_and_free() =>
        Assert.Equal(
            "Memory: 24 GB of 32 GB in use (75 %), 8 GB free.",
            ComputerReport.Memory(new MemoryStatus(32 * Gigabyte, 8 * Gigabyte)));

    [Fact]
    public void Describes_each_disk_with_its_free_space() =>
        Assert.Equal(
            "Disks: C: 1.03 TB free of 1.82 TB (43 % used); E: (USB) 512 MB free of 14.5 GB (97 % used), removable.",
            ComputerReport.Disks(
            [
                new DiskStatus("C:", string.Empty, 1862 * Gigabyte, 1058 * Gigabyte, Removable: false),
                new DiskStatus("E:", "USB", (ulong)(14.5 * Gigabyte), Gigabyte / 2, Removable: true),
            ]));

    [Fact]
    public void Describes_the_graphics_card_with_whatever_details_it_has() =>
        Assert.Equal(
            "Graphics card: NVIDIA GeForce RTX 5070 Ti, 7 % busy, 11.1 GB of 15.9 GB video memory in use, 43 °C; Intel UHD.",
            ComputerReport.Graphics(
            [
                new GraphicsStatus("NVIDIA GeForce RTX 5070 Ti", 7, (ulong)(11.1 * Gigabyte), (ulong)(15.9 * Gigabyte), 43),
                new GraphicsStatus("Intel UHD"),
            ]));

    [Theory]
    [InlineData(null, "Battery: this computer has no battery; it runs on mains power.")]
    [InlineData(80, "Battery: 80 %, on battery, about 2 hours and 30 minutes left.")]
    public void Describes_the_battery(int? percent, string expected)
    {
        var battery = percent is null ? null : new BatteryStatus(percent, PluggedIn: false, Charging: false, TimeSpan.FromMinutes(150));

        Assert.Equal(expected, ComputerReport.Battery(battery));
    }

    [Fact]
    public void Describes_the_system_and_how_long_it_has_been_on() =>
        Assert.Equal(
            "System: Windows 11 Pro 26H2 (build 26300), computer name DESKTOP, switched on for 1 day and 1 hour.",
            ComputerReport.System(new SystemStatus("Windows 11 Pro", "26H2", 26300, "DESKTOP", TimeSpan.FromHours(25))));

    [Fact]
    public void Lists_the_programs_using_the_most_processor_and_memory()
    {
        var report = ComputerReport.Processes(
        [
            new ProcessUsage("chrome", 12, 18.4, 3 * Gigabyte),
            new ProcessUsage("devenv", 1, 4, 2 * Gigabyte),
            new ProcessUsage("explorer", 1, 0.1, Gigabyte / 4),
        ]);

        Assert.Equal(
            "Using the most processor: chrome (12 processes) 18 %, devenv 4 %. Using the most memory: chrome (12 processes) 3 GB, devenv 2 GB, explorer 256 MB.",
            report);
    }

    [Fact]
    public void Says_so_when_nothing_is_using_the_processor() =>
        Assert.StartsWith(
            "Using the most processor: nothing, the processor is idle.",
            ComputerReport.Processes([new ProcessUsage("explorer", 1, 0.1, Gigabyte)]));

    [Fact]
    public void Says_so_when_there_is_no_network() =>
        Assert.Equal("Network: not connected to any network.", ComputerReport.Network([]));
}
