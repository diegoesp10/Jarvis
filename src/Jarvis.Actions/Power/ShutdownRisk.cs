namespace Jarvis.Actions.Power;

internal enum ShutdownRiskKind
{
    UnsavedWork,
    Installing,
    UpdatingWindows,
}

internal sealed record ShutdownRisk(ShutdownRiskKind Kind, string Source);
