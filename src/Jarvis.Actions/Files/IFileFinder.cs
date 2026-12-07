using Jarvis.Actions.Folders;

namespace Jarvis.Actions.Files;

internal interface IFileFinder
{
    Task<FileSearch> FindAsync(string query, FileKind kind, PersonalFolder? folder, CancellationToken ct);
}
