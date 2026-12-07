using Jarvis.Core.Tools;
using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Reporting;
using Jarvis.Evaluation.Running;
using Jarvis.Evaluation.Scoring;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Jarvis.Evaluation;

internal sealed class EvaluationSession(
    EvaluationRunner runner,
    IEnumerable<IAssistantTool> tools,
    IConfiguration configuration,
    IOptions<EvaluationOptions> options,
    TimeProvider timeProvider)
{
    private const string ModelKey = "Jarvis:Ollama:Model";

    private readonly EvaluationOptions settings = options.Value;

    public async Task<int> RunAsync(CancellationToken ct)
    {
        var file = await CaseFile.LoadAsync(CaseFile.Locate(settings.Cases), ct);
        var cases = file.Cases.Where(IsSelected).ToList();
        var model = configuration[ModelKey] ?? "unknown model";
        var catalog = ToolCatalog.Measure(tools);
        var report = new ConsoleReport(Console.Out);
        report.Header(model, cases.Count, settings.Repetitions, catalog);

        var ranAt = timeProvider.GetLocalNow();
        var results = new List<CaseResult>(cases.Count * settings.Repetitions);
        for (var round = 0; round < settings.Repetitions; round++)
        {
            foreach (var evaluationCase in cases)
            {
                var result = await runner.RunAsync(evaluationCase, file.Defaults, ct);
                report.Case(result);
                results.Add(result);
            }
        }

        var scorecard = Scorecard.From(results);
        report.Summary(scorecard, results);
        report.Saved(await ReportFile.Of(model, ranAt, catalog, scorecard, results).SaveAsync(settings.ReportFolder, ct));
        return scorecard.Passed == scorecard.Cases ? 0 : 1;
    }

    private bool IsSelected(EvaluationCase evaluationCase) =>
        string.IsNullOrWhiteSpace(settings.Category)
        || string.Equals(evaluationCase.Category, settings.Category, StringComparison.OrdinalIgnoreCase);
}
