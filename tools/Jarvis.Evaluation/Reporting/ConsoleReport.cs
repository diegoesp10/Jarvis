using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Reporting;

internal sealed class ConsoleReport(TextWriter output)
{
    private const string Indent = "                              ";
    private const int MaxReplyLength = 140;

    public void Header(string model, int cases, int repetitions, ToolCatalog catalog)
    {
        var rounds = repetitions > 1 ? $" x {repetitions}" : string.Empty;
        output.WriteLine($"{model} · {cases} cases{rounds} · {catalog.Tools} tools (~{catalog.ApproximateTokens} tokens of tool definitions)");
        output.WriteLine();
    }

    public void Case(CaseResult result)
    {
        var status = result.Score.Passed ? "PASS" : "FAIL";
        var firstWords = result.FirstWords is { } elapsed ? $"{elapsed.TotalSeconds,5:0.0} s" : "    - ";
        output.WriteLine($" {status}  {result.Case.Category,-15} {firstWords}  {result.Case.Request}");

        if (result.Calls.Count == 0)
            output.WriteLine($"{Indent}(no tools)");

        foreach (var call in result.Calls)
            output.WriteLine($"{Indent}{call.Tool} {CompactJson.Of(call.Arguments)}");

        if (!result.Score.Passed)
            output.WriteLine($"{Indent}expected: {Expected(result.Case)}");

        if (result.Error is not null)
            output.WriteLine($"{Indent}error: {result.Error}");
        else if (result.Reply.Length > 0)
            output.WriteLine($"{Indent}» {Shorten(result.Reply.ReplaceLineEndings(" "))}");
    }

    public void Summary(Scorecard scorecard, IReadOnlyList<CaseResult> results)
    {
        output.WriteLine();
        output.WriteLine(
            $"Passed {scorecard.Passed}/{scorecard.Cases} ({scorecard.PassRate:P0}) · tool F1 {scorecard.ToolF1:0.00} · "
            + $"step F1 {scorecard.StepF1:0.00} · arguments {scorecard.ArgumentAccuracy:P0}");
        output.WriteLine(
            $"First words: median {Seconds(scorecard.FirstWordsMedianSeconds)}, p95 {Seconds(scorecard.FirstWordsP95Seconds)} · "
            + $"whole turn: median {scorecard.TotalMedianSeconds:0.0} s");

        var categories = results
            .GroupBy(result => result.Case.Category, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key} {group.Count(result => result.Score.Passed)}/{group.Count()}");
        output.WriteLine($"By category: {string.Join(" · ", categories)}");
    }

    public void Saved(string path) => output.WriteLine($"Report saved to {path}");

    private static string Expected(EvaluationCase evaluationCase)
    {
        var calls = evaluationCase.Expect.Count == 0
            ? "no tools"
            : string.Join(" -> ", evaluationCase.Expect.Select(call => call.Arguments is { Count: > 0 } arguments
                ? $"{call.Tool} {CompactJson.Of(arguments)}"
                : call.Tool));

        return evaluationCase.Forbid is { Count: > 0 } forbid ? $"{calls}, never {string.Join(", ", forbid)}" : calls;
    }

    private static string Seconds(double? value) => value is { } seconds ? $"{seconds:0.0} s" : "-";

    private static string Shorten(string text) => text.Length <= MaxReplyLength ? text : string.Concat(text.AsSpan(0, MaxReplyLength), "…");
}
