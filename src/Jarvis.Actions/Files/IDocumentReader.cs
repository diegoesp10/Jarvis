namespace Jarvis.Actions.Files;

internal interface IDocumentReader
{
    bool CanRead(string path);

    Task<DocumentText> ReadAsync(string path, int maxCharacters, CancellationToken ct);
}
