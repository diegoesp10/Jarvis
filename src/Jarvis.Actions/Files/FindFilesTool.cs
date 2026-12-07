using System.ComponentModel;
using System.Globalization;
using Jarvis.Actions.Folders;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Files;

internal sealed record FindFilesArguments(
    [Description("Words in the file or folder name, as the user said them.")] string Query,
    [Description("The kind of file, when the user says it: a document, photo, song, video or folder.")] FileKind Kind = FileKind.Any,
    [Description("Only search this folder, when the user names one.")] PersonalFolder? Folder = null);

internal sealed class FindFilesTool(IFileFinder finder) : AssistantTool<FindFilesArguments>
{
    public const int MaxListed = 10;

    public override string Name => "find_files";

    public override string Description =>
        "Finds files or folders by name in the user's folders (desktop, documents, downloads, pictures, music, videos and OneDrive). "
        + "Returns their full paths, newest first, for open_file, read_file or delete_file.";

    protected override async Task<string> ExecuteAsync(FindFilesArguments args, ToolContext context, CancellationToken ct)
    {
        if (FileNameMatch.Words(args.Query).Count == 0)
            return "Error: say which name to look for.";

        var search = await finder.FindAsync(args.Query, args.Kind, args.Folder, ct);
        if (search.Files.Count == 0)
            return search.Complete ? $"Found nothing named \"{args.Query}\"." : $"Found nothing named \"{args.Query}\" before the search ran out of time; ask for a folder to search.";

        var listed = search.Files.Take(MaxListed).Select((file, index) => $"{index + 1}. {file.Path} ({Describe(file)})");
        var more = search.Files.Count > MaxListed || !search.Complete
            ? " There are more matches; ask the user for more of the name or a folder if none of these is right."
            : string.Empty;
        return $"Found {Math.Min(search.Files.Count, MaxListed)}: {string.Join("; ", listed)}.{more}";
    }

    private static string Describe(FoundFile file)
    {
        var modified = file.Modified.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return file.IsFolder
            ? $"folder, modified {modified}"
            : $"{FileNameMatch.KindOf(file)}, {Size(file.Size)}, modified {modified}";
    }

    private static string Size(long bytes) => bytes switch
    {
        >= 1024 * 1024 * 1024 => string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024d * 1024 * 1024):0.#} GB"),
        >= 1024 * 1024 => string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024d * 1024):0.#} MB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{Math.Max(1, bytes / 1024)} KB"),
    };
}
