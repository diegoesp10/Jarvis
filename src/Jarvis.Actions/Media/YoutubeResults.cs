using System.Text.RegularExpressions;

namespace Jarvis.Actions.Media;

internal static partial class YoutubeResults
{
    public static Uri? FirstPlayable(string page, bool playlist)
    {
        if (playlist && PlaylistWatch().Match(page) is { Success: true } list)
            return new Uri($"https://www.youtube.com/watch?v={list.Groups["video"].Value}&list={list.Groups["list"].Value}");

        return Video().Match(page) is { Success: true } video
            ? new Uri($"https://www.youtube.com/watch?v={video.Groups["video"].Value}")
            : null;
    }

    [GeneratedRegex("\"watchEndpoint\":\\{\"videoId\":\"(?<video>[\\w-]{11})\",\"playlistId\":\"(?<list>[\\w-]+)\"")]
    private static partial Regex PlaylistWatch();

    [GeneratedRegex("\"videoRenderer\":\\{\"videoId\":\"(?<video>[\\w-]{11})\"")]
    private static partial Regex Video();
}
