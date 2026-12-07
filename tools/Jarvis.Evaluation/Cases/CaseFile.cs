using System.Text.Json;

namespace Jarvis.Evaluation.Cases;

internal sealed record CaseFile(IReadOnlyDictionary<string, string> Defaults, IReadOnlyList<EvaluationCase> Cases)
{
    public static async Task<CaseFile> LoadAsync(string path, CancellationToken ct)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync(stream, EvaluationJson.Default.CaseFile, ct)
            ?? throw new InvalidDataException($"{path} has no evaluation cases.");
    }

    public static string Locate(string path) =>
        Path.IsPathRooted(path) || File.Exists(path) ? Path.GetFullPath(path) : Path.Combine(AppContext.BaseDirectory, path);
}
