namespace Jarvis.Actions.Files;

internal sealed record FoundFile(string Path, bool IsFolder, long Size, DateTimeOffset Modified);

internal sealed record FileSearch(IReadOnlyList<FoundFile> Files, bool Complete);
