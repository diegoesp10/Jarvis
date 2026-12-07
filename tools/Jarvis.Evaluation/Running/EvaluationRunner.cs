using System.Text;
using Jarvis.Core.Conversation;
using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Running;

internal sealed class EvaluationRunner(IConversationEngine engine, CallRecorder recorder, TimeProvider timeProvider)
{
    public async Task<CaseResult> RunAsync(EvaluationCase evaluationCase, IReadOnlyDictionary<string, string> defaults, CancellationToken ct)
    {
        await engine.ResetAsync(ct);
        recorder.Begin(CannedResults(defaults, evaluationCase.Results));

        var started = timeProvider.GetTimestamp();
        TimeSpan? firstWords = null;
        var reply = new StringBuilder();
        string? error = null;
        try
        {
            await foreach (var delta in engine.AskAsync(evaluationCase.Request, Unattended.Context, ct))
            {
                firstWords ??= timeProvider.GetElapsedTime(started);
                reply.Append(delta);
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            error = ex.Message;
        }

        var total = timeProvider.GetElapsedTime(started);
        IReadOnlyList<ToolCall> calls = [.. recorder.Calls];
        return new CaseResult(
            evaluationCase,
            calls,
            CaseScorer.Score(evaluationCase, calls, failed: error is not null),
            firstWords,
            total,
            reply.ToString().Trim(),
            error);
    }

    private static Dictionary<string, string> CannedResults(
        IReadOnlyDictionary<string, string> defaults,
        IReadOnlyDictionary<string, string>? overrides)
    {
        var results = new Dictionary<string, string>(defaults, StringComparer.Ordinal);
        foreach (var (tool, result) in overrides ?? new Dictionary<string, string>())
            results[tool] = result;

        return results;
    }
}
