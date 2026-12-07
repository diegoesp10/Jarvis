using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Reporting;

internal sealed record CaseReport(
    string Request,
    string Category,
    bool Passed,
    IReadOnlyList<ToolCall> Calls,
    double? FirstWordsSeconds,
    double TotalSeconds,
    string Reply,
    string? Error);

internal sealed record ReportFile(string Model, DateTimeOffset RanAt, ToolCatalog Catalog, Scorecard Summary, IReadOnlyList<CaseReport> Cases)
{
    private static readonly JsonSerializerOptions Readable = new(EvaluationJson.Default.Options)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public static ReportFile Of(string model, DateTimeOffset ranAt, ToolCatalog catalog, Scorecard summary, IReadOnlyList<CaseResult> results) =>
        new(model, ranAt, catalog, summary, [.. results.Select(Describe)]);

    public async Task<string> SaveAsync(string folder, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var path = Path.GetFullPath(Path.Combine(folder, $"{FileSafe(Model)}-{RanAt:yyyyMMdd-HHmmss}.json"));
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, this, Readable, ct);
        return path;
    }

    private static CaseReport Describe(CaseResult result) => new(
        result.Case.Request,
        result.Case.Category,
        result.Score.Passed,
        result.Calls,
        result.FirstWords?.TotalSeconds,
        result.Total.TotalSeconds,
        result.Reply,
        result.Error);

    private static string FileSafe(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(name.Select(character => invalid.Contains(character) ? '_' : character));
    }
}
