namespace Jarvis.Actions.Updates;

internal interface IPackageManager
{
    Task<IReadOnlyList<PackageUpdate>> ListUpdatesAsync(CancellationToken ct);

    void StartUpgrade(PackageUpdate? package);
}
