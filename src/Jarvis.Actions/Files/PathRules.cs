namespace Jarvis.Actions.Files;

internal static class PathRules
{
    public static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    public static bool IsSame(string path, string other) => string.Equals(Normalize(path), Normalize(other), StringComparison.OrdinalIgnoreCase);

    public static bool IsWithin(string path, string folder)
    {
        var normalizedFolder = Normalize(folder) + Path.DirectorySeparatorChar;
        return Normalize(path).StartsWith(normalizedFolder, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsSameOrWithin(string path, string folder) => IsSame(path, folder) || IsWithin(path, folder);

    public static bool IsDriveRoot(string path)
    {
        var full = Path.GetFullPath(path);
        return string.Equals(Path.TrimEndingDirectorySeparator(full), Path.TrimEndingDirectorySeparator(Path.GetPathRoot(full) ?? string.Empty), StringComparison.OrdinalIgnoreCase);
    }
}
