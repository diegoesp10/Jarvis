namespace Jarvis.Evaluation.Scoring;

internal sealed record CaseScore(
    int ExpectedTools,
    int CalledTools,
    int MatchedTools,
    int ExpectedSteps,
    int CalledSteps,
    int MatchedSteps,
    int ExpectedArguments,
    int MatchedArguments,
    bool Passed);
