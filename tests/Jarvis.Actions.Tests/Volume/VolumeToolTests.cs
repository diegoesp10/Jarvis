using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Volume;

namespace Jarvis.Actions.Tests.Volume;

public sealed class VolumeToolTests
{
    [Theory]
    [InlineData(40, """{"direction":"up"}""", 50)]
    [InlineData(95, """{"direction":"up","step":10}""", 100)]
    [InlineData(5, """{"direction":"down"}""", 0)]
    [InlineData(60, """{"direction":"down","step":-25}""", 35)]
    public async Task Changes_the_volume_within_bounds(int start, string arguments, int expected)
    {
        var volume = new FakeVolume(start);

        var result = await ToolRunner.RunAsync(new ChangeVolumeTool(volume), arguments);

        Assert.Equal(expected, volume.Level);
        Assert.Equal($"Volume changed from {start}% to {expected}%.", result);
    }

    [Fact]
    public async Task Setting_an_audible_level_unmutes()
    {
        var volume = new FakeVolume(0, muted: true);

        await ToolRunner.RunAsync(new SetVolumeTool(volume), """{"level":30}""");

        Assert.Equal(new VolumeState(30, false), volume.Read());
    }

    [Fact]
    public async Task Raising_the_volume_unmutes_but_lowering_it_does_not()
    {
        var volume = new FakeVolume(50, muted: true);

        await ToolRunner.RunAsync(new ChangeVolumeTool(volume), """{"direction":"down"}""");
        Assert.True(volume.IsMuted);

        await ToolRunner.RunAsync(new ChangeVolumeTool(volume), """{"direction":"up"}""");
        Assert.False(volume.IsMuted);
    }
}
