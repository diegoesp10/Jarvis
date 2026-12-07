using Jarvis.Evaluation.Cases;

namespace Jarvis.Evaluation.Scoring;

internal sealed record CaseResult(
    EvaluationCase Case,
    IReadOnlyList<ToolCall> Calls,
    CaseScore Score,
    TimeSpan? FirstWords,
    TimeSpan Total,
    string Reply,
    string? Error);
