using Jarvis.Actions.Computer;

namespace Jarvis.Actions.Tests.Computer;

public sealed class ComputerParsingTests
{
    [Fact]
    public void Reads_every_graphics_card_that_nvidia_smi_reports()
    {
        var cards = NvidiaSmi.Parse("NVIDIA GeForce RTX 5070 Ti, 7, 11373, 16303, 43\r\nNVIDIA T400, [N/A], 10, 2048, 38\r\n");

        Assert.Equal(
            [
                new GraphicsStatus("NVIDIA GeForce RTX 5070 Ti", 7, 11373UL * 1024 * 1024, 16303UL * 1024 * 1024, 43),
                new GraphicsStatus("NVIDIA T400", null, 10UL * 1024 * 1024, 2048UL * 1024 * 1024, 38),
            ],
            cards);
    }

    [Fact]
    public void Ignores_nvidia_smi_errors() => Assert.Empty(NvidiaSmi.Parse("NVIDIA-SMI has failed because it couldn't communicate."));

    [Theory]
    [InlineData("Windows 10 Pro", 26300, "Windows 11 Pro")]
    [InlineData("Windows 10 Home", 19045, "Windows 10 Home")]
    public void Names_windows_11_correctly_although_the_registry_says_10(string product, int build, string expected) =>
        Assert.Equal(expected, WindowsEdition.Normalize(product, build));
}
