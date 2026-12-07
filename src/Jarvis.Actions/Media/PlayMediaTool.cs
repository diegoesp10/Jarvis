using System.ComponentModel;
using Jarvis.Actions.Desktop;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Media;

internal sealed record PlayMediaArguments(
    [Description("What to play: a song, artist, album, playlist or genre, as the user said it.")] string Query,
    [Description("Where to play it. Spotify unless the user asks for YouTube.")] MediaService Service = MediaService.Spotify,
    [Description("True when the user asked for a playlist or a list.")] bool Playlist = false);

internal sealed class PlayMediaTool(IShellLauncher shell, IDesktop desktop, IVideoSearch videos, TimeProvider timeProvider)
    : AssistantTool<PlayMediaArguments>
{
    public static readonly TimeSpan WindowTimeout = TimeSpan.FromSeconds(8);
    public static readonly TimeSpan PlayTimeout = TimeSpan.FromSeconds(8);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    public override string Name => "play_media";

    public override string Description =>
        "Searches and plays music, playlists or videos on Spotify or on YouTube in the browser.";

    protected override Task<string> ExecuteAsync(PlayMediaArguments args, ToolContext context, CancellationToken ct) =>
        args.Service switch
        {
            MediaService.Youtube => PlayOnYoutubeAsync(args, ct),
            _ => PlayOnSpotifyAsync(args, ct),
        };

    private async Task<string> PlayOnYoutubeAsync(PlayMediaArguments args, CancellationToken ct)
    {
        if (await videos.FindAsync(args.Query, args.Playlist, ct) is { } video)
        {
            shell.Open(video.AbsoluteUri);
            return $"Playing {args.Query} on YouTube in the browser.";
        }

        shell.Open($"https://www.youtube.com/results?search_query={Uri.EscapeDataString(args.Query)}");
        return $"Could not find {args.Query} directly, so the YouTube search is open in the browser.";
    }

    private async Task<string> PlayOnSpotifyAsync(PlayMediaArguments args, CancellationToken ct)
    {
        var query = args.Playlist ? $"{args.Query} playlist" : args.Query;
        shell.Open($"spotify:search:{Uri.EscapeDataString(query)}");

        if (await WaitForSpotifyAsync(ct) is not { } window)
            return $"Asked Spotify to search {args.Query}, but its window did not appear.";

        return await desktop.PressPlayAsync(window, PlayTimeout, ct)
            ? $"Playing {args.Query} on Spotify."
            : $"Spotify is showing the search for {args.Query} but play could not be pressed by itself. "
                + "Use read_app with Spotify and click_element on the right result.";
    }

    private async Task<DesktopWindow?> WaitForSpotifyAsync(CancellationToken ct)
    {
        var started = timeProvider.GetTimestamp();
        while (true)
        {
            if (await desktop.FindWindowAsync(nameof(MediaService.Spotify), ct) is { } window)
                return window;

            if (timeProvider.GetElapsedTime(started) >= WindowTimeout)
                return null;

            await Task.Delay(PollInterval, timeProvider, ct);
        }
    }
}
