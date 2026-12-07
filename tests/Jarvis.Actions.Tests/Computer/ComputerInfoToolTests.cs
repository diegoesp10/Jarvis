using Jarvis.Actions.Computer;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Computer;

public sealed class ComputerInfoToolTests
{
    private readonly FakeComputerInfo computer = new();

    [Fact]
    public async Task Gives_an_overview_by_default()
    {
        var result = await ToolRunner.RunAsync(new ComputerInfoTool(computer), "{}");

        Assert.Contains("System: Windows 11 Pro", result);
        Assert.Contains("Processor: Ryzen, 32 threads, 12 % busy", result);
        Assert.Contains("Memory:", result);
        Assert.Contains("Disks: C:", result);
        Assert.Contains("Graphics card: RTX", result);
        Assert.Contains("Battery:", result);
        Assert.DoesNotContain("Using the most", result);
    }

    [Theory]
    [InlineData("processes", "Using the most processor: chrome")]
    [InlineData("network", "Network: Ethernet \"Ethernet\" at 1 Gbps, address 192.168.1.10.")]
    [InlineData("disks", "Disks: C:")]
    public async Task Reads_only_the_part_the_user_asked_about(string topic, string expected)
    {
        var result = await ToolRunner.RunAsync(new ComputerInfoTool(computer), $$"""{"topic":"{{topic}}"}""");

        Assert.StartsWith(expected, result);
    }
}
