using System.Runtime.InteropServices;
using Jarvis.Actions.Shell;

namespace Jarvis.Actions.Applications;

internal sealed class ShellAppCatalog(TimeProvider timeProvider) : IAppCatalog, IDisposable
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim gate = new(1, 1);
    private IReadOnlyList<InstalledApp> apps = [];
    private long loadedAt;

    public async Task<IReadOnlyList<InstalledApp>> GetAppsAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (apps.Count == 0 || timeProvider.GetElapsedTime(loadedAt) > CacheLifetime)
            {
                apps = await StaThread.RunAsync(ReadAppsFolder);
                loadedAt = timeProvider.GetTimestamp();
            }

            return apps;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();

    private static List<InstalledApp> ReadAppsFolder()
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application", throwOnError: true)!;
        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            var items = shell.NameSpace("shell:AppsFolder").Items();
            var count = (int)items.Count;
            var result = new List<InstalledApp>(count);
            for (var index = 0; index < count; index++)
            {
                var item = items.Item(index);
                result.Add(new InstalledApp((string)item.Name, (string)item.Path));
            }

            return result;
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }
}
