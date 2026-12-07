namespace Jarvis.Actions.Power;

internal interface IShutdownRisks
{
    Task<IReadOnlyList<ShutdownRisk>> FindAsync(CancellationToken ct);
}
