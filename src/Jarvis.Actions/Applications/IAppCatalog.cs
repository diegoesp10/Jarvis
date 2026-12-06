namespace Jarvis.Actions.Applications;

internal interface IAppCatalog
{
    Task<IReadOnlyList<InstalledApp>> GetAppsAsync(CancellationToken ct);
}
