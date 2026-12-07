using Microsoft.Extensions.Logging;

namespace Jarvis.Actions.Media;

internal sealed partial class YoutubeVideoSearch(ILogger<YoutubeVideoSearch> logger) : IVideoSearch, IDisposable
{
    private const string PlaylistFilter = "EgIQAw%253D%253D";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

    private readonly HttpClient http = CreateClient();

    public async Task<Uri?> FindAsync(string query, bool playlist, CancellationToken ct)
    {
        var address = $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(query)}&hl=es"
            + (playlist ? $"&sp={PlaylistFilter}" : string.Empty);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            return YoutubeResults.FirstPlayable(await http.GetStringAsync(address, timeout.Token), playlist);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            LogSearchFailed(ex);
            return null;
        }
    }

    public void Dispose() => http.Dispose();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15), UseCookies = false });
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("es-ES");
        client.DefaultRequestHeaders.Add("Cookie", "SOCS=CAI");
        return client;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "YouTube search failed")]
    private partial void LogSearchFailed(Exception exception);
}
