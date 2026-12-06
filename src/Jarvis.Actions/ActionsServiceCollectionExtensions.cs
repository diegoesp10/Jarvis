using Jarvis.Actions.Applications;
using Jarvis.Actions.Folders;
using Jarvis.Actions.Media;
using Jarvis.Actions.Power;
using Jarvis.Actions.Shell;
using Jarvis.Actions.Time;
using Jarvis.Actions.Volume;
using Jarvis.Actions.Web;
using Jarvis.Core.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Jarvis.Actions;

public static class ActionsServiceCollectionExtensions
{
    public static IServiceCollection AddJarvisActions(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ISystemVolume, WindowsSystemVolume>();
        services.TryAddSingleton<IMediaKeys, WindowsMediaKeys>();
        services.TryAddSingleton<IShellLauncher, WindowsShellLauncher>();
        services.TryAddSingleton<IAppCatalog, ShellAppCatalog>();
        services.TryAddSingleton<IRunningApps, WindowsRunningApps>();
        services.TryAddSingleton<IPowerControl, WindowsPowerControl>();

        services.AddSingleton<IAssistantTool, GetCurrentTimeTool>();
        services.AddSingleton<IAssistantTool, SetVolumeTool>();
        services.AddSingleton<IAssistantTool, ChangeVolumeTool>();
        services.AddSingleton<IAssistantTool, SetMuteTool>();
        services.AddSingleton<IAssistantTool, ControlMediaTool>();
        services.AddSingleton<IAssistantTool, OpenApplicationTool>();
        services.AddSingleton<IAssistantTool, CloseApplicationTool>();
        services.AddSingleton<IAssistantTool, OpenWebsiteTool>();
        services.AddSingleton<IAssistantTool, SearchWebTool>();
        services.AddSingleton<IAssistantTool, OpenFolderTool>();
        services.AddSingleton<IAssistantTool, LockComputerTool>();
        services.AddSingleton<IAssistantTool, PowerTool>();

        return services;
    }
}
