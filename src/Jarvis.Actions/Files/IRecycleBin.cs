namespace Jarvis.Actions.Files;

internal interface IRecycleBin
{
    bool CanRecycle(string path);

    Task<bool> RecycleAsync(string path, CancellationToken ct);
}
