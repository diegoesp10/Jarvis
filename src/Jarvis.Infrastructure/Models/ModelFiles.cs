namespace Jarvis.Infrastructure.Models;

internal static class ModelFiles
{
    public static string Find(string directory, string pattern, bool? int8 = null)
    {
        var matches = Directory.GetFiles(directory, pattern)
            .Where(path => int8 is null || path.Contains(".int8.", StringComparison.OrdinalIgnoreCase) == int8)
            .ToArray();

        return matches.Length == 1
            ? matches[0]
            : throw new FileNotFoundException(
                $"Expected exactly one {(int8 is true ? "int8 " : "")}'{pattern}' in '{directory}', found {matches.Length}.");
    }
}
