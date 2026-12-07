using System.Collections.Frozen;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Files;

internal static class FileNameMatch
{
    private static readonly FrozenDictionary<FileKind, FrozenSet<string>> Extensions = new Dictionary<FileKind, FrozenSet<string>>
    {
        [FileKind.Document] = Set(".pdf", ".doc", ".docx", ".odt", ".rtf", ".txt", ".md", ".xls", ".xlsx", ".ods", ".csv", ".ppt", ".pptx", ".odp", ".epub"),
        [FileKind.Image] = Set(".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".heic", ".tif", ".tiff", ".svg", ".raw", ".ico"),
        [FileKind.Audio] = Set(".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg", ".wma", ".opus"),
        [FileKind.Video] = Set(".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".m4v", ".mpg", ".mpeg"),
    }.ToFrozenDictionary();

    public static IReadOnlyList<string> Words(string query) =>
        TextNormalization.WithoutAccents(query)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Trim('.', ',', ';', ':', '"', '\'', '¿', '?', '¡', '!'))
            .Where(word => word.Length > 0)
            .ToList();

    public static bool Matches(string name, IReadOnlyList<string> words)
    {
        var normalized = TextNormalization.WithoutAccents(name);
        return words.All(word => normalized.Contains(word, StringComparison.Ordinal));
    }

    public static bool IsKind(string name, bool isFolder, FileKind kind) => kind switch
    {
        FileKind.Any => true,
        FileKind.Folder => isFolder,
        _ => !isFolder && Extensions[kind].Contains(Path.GetExtension(name)),
    };

    public static string KindOf(FoundFile file)
    {
        if (file.IsFolder)
            return "folder";

        var extension = Path.GetExtension(file.Path);
        return Extensions.FirstOrDefault(pair => pair.Value.Contains(extension)).Key switch
        {
            FileKind.Document => "document",
            FileKind.Image => "image",
            FileKind.Audio => "audio",
            FileKind.Video => "video",
            _ => "file",
        };
    }

    private static FrozenSet<string> Set(params string[] extensions) => extensions.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
}
