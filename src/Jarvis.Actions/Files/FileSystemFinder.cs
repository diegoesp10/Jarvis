using System.Collections.Frozen;
using System.IO.Enumeration;
using Jarvis.Actions.Folders;

namespace Jarvis.Actions.Files;

internal sealed class FileSystemFinder(SystemLocations locations) : IFileFinder
{
    public const int MaxMatches = 200;
    public const int MaxDepth = 8;

    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(4);

    private static readonly FrozenSet<string> SkippedFolders = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, "node_modules", ".git", ".vs", "bin", "obj", "$RECYCLE.BIN", "AppData");

    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        MaxRecursionDepth = MaxDepth,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
    };

    public Task<FileSearch> FindAsync(string query, FileKind kind, PersonalFolder? folder, CancellationToken ct) =>
        Task.Run(() => Find(FileNameMatch.Words(query), kind, locations.SearchRoots(folder), ct), ct);

    private static FileSearch Find(IReadOnlyList<string> words, FileKind kind, IReadOnlyList<string> roots, CancellationToken ct)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(Budget);

        List<FoundFile> found = [];
        var complete = true;
        foreach (var root in roots)
        {
            foreach (var file in Enumerate(root, words, kind))
            {
                if (budget.IsCancellationRequested || found.Count >= MaxMatches)
                {
                    ct.ThrowIfCancellationRequested();
                    complete = false;
                    break;
                }

                found.Add(file);
            }

            if (!complete)
                break;
        }

        return new FileSearch([.. found.OrderByDescending(file => file.Modified)], complete);
    }

    private static FileSystemEnumerable<FoundFile> Enumerate(string root, IReadOnlyList<string> words, FileKind kind) =>
        new(root, static (ref entry) => new FoundFile(entry.ToFullPath(), entry.IsDirectory, entry.Length, entry.LastWriteTimeUtc), Options)
        {
            ShouldRecursePredicate = static (ref entry) => !SkippedFolders.Contains(entry.FileName.ToString()),
            ShouldIncludePredicate = (ref entry) =>
            {
                var name = entry.FileName.ToString();
                return FileNameMatch.IsKind(name, entry.IsDirectory, kind) && FileNameMatch.Matches(name, words);
            },
        };
}
