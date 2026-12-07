using Jarvis.Actions.Media;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Media;

public sealed class PlayMediaToolTests
{
    private readonly RecordingShell shell = new();
    private readonly FakeDesktop desktop = new(TestWindows.Of("Spotify", "Spotify", "Spotify Premium"));

    [Fact]
    public async Task Plays_the_video_found_on_youtube()
    {
        var videos = new FakeVideoSearch(new Uri("https://www.youtube.com/watch?v=rFZHOHl-L8A"));

        var result = await ToolRunner.RunAsync(Tool(videos), """{"query":"lofi","service":"youtube","playlist":true}""");

        Assert.Equal(["lofi (playlist)"], videos.Searches);
        Assert.Equal(["https://www.youtube.com/watch?v=rFZHOHl-L8A"], shell.Opened);
        Assert.Equal("Playing lofi on YouTube in the browser.", result);
    }

    [Fact]
    public async Task Opens_the_youtube_search_when_nothing_is_found()
    {
        await ToolRunner.RunAsync(Tool(new FakeVideoSearch(null)), """{"query":"rock español","service":"youtube"}""");

        Assert.Equal(["https://www.youtube.com/results?search_query=rock%20espa%C3%B1ol"], shell.Opened);
    }

    [Fact]
    public async Task Searches_spotify_and_presses_play()
    {
        var result = await ToolRunner.RunAsync(Tool(new FakeVideoSearch(null)), """{"query":"Bad Bunny","playlist":true}""");

        Assert.Equal(["spotify:search:Bad%20Bunny%20playlist"], shell.Opened);
        Assert.Equal(["play Spotify"], desktop.Actions);
        Assert.Equal("Playing Bad Bunny on Spotify.", result);
    }

    [Fact]
    public async Task Hands_over_to_the_app_tools_when_play_cannot_be_pressed()
    {
        desktop.PlayPressed = false;

        var result = await ToolRunner.RunAsync(Tool(new FakeVideoSearch(null)), """{"query":"Bad Bunny"}""");

        Assert.Contains("read_app", result);
    }

    private PlayMediaTool Tool(IVideoSearch videos) => new(shell, desktop, videos, TimeProvider.System);
}
