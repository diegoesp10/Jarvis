using Jarvis.Actions.Media;

namespace Jarvis.Actions.Tests.Media;

public sealed class YoutubeResultsTests
{
    private const string Page =
        """{"contents":[{"videoRenderer":{"videoId":"rFZHOHl-L8A","title":"lofi"}},{"lockupViewModel":{"contentId":"PLXIclLvfETS3AgCnZg4N6QqHu_T27XKIq","onTap":{"watchEndpoint":{"videoId":"A7uNvvAKsYU","playlistId":"PLXIclLvfETS3AgCnZg4N6QqHu_T27XKIq"}}}}]}""";

    [Fact]
    public void Plays_the_first_video_found()
    {
        Assert.Equal(new Uri("https://www.youtube.com/watch?v=rFZHOHl-L8A"), YoutubeResults.FirstPlayable(Page, playlist: false));
    }

    [Fact]
    public void Plays_the_first_playlist_from_its_first_video()
    {
        Assert.Equal(
            new Uri("https://www.youtube.com/watch?v=A7uNvvAKsYU&list=PLXIclLvfETS3AgCnZg4N6QqHu_T27XKIq"),
            YoutubeResults.FirstPlayable(Page, playlist: true));
    }

    [Fact]
    public void Finds_nothing_on_a_page_without_results() =>
        Assert.Null(YoutubeResults.FirstPlayable("<html>consent</html>", playlist: true));
}
