namespace Jarvis.Evaluation.Cases;

internal sealed record EvaluationCase(
    string Request,
    string Category,
    IReadOnlyList<ExpectedCall> Expect,
    IReadOnlyList<string>? Forbid = null,
    IReadOnlyList<string>? Allow = null,
    IReadOnlyDictionary<string, string>? Results = null);
