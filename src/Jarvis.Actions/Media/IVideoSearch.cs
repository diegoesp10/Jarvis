namespace Jarvis.Actions.Media;

internal interface IVideoSearch
{
    Task<Uri?> FindAsync(string query, bool playlist, CancellationToken ct);
}
