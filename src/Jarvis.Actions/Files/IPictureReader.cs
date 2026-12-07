namespace Jarvis.Actions.Files;

internal interface IPictureReader
{
    bool CanRead(string path);

    Task<byte[]> ReadAsync(string path, CancellationToken ct);
}
