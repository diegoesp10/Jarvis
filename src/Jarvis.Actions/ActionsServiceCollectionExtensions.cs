using Jarvis.Actions.Applications;
using Jarvis.Actions.Clipboard;
using Jarvis.Actions.Computer;
using Jarvis.Actions.Desktop;
using Jarvis.Actions.Files;
using Jarvis.Actions.Folders;
using Jarvis.Actions.Media;
using Jarvis.Actions.Power;
using Jarvis.Actions.Settings;
using Jarvis.Actions.Shell;
using Jarvis.Actions.Time;
using Jarvis.Actions.Updates;
using Jarvis.Actions.Voice;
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
        services.TryAddSingleton<IPackageManager, WingetPackageManager>();
        services.TryAddSingleton<IDesktop, FlaUiDesktop>();
        services.TryAddSingleton<DesktopGuard>();
        services.TryAddSingleton<IVideoSearch, YoutubeVideoSearch>();
        services.TryAddSingleton<IShutdownRisks, WindowsShutdownRisks>();
        services.TryAddSingleton<IComputerInfo, WindowsComputerInfo>();
        services.TryAddSingleton(_ => SystemLocations.Current());
        services.TryAddSingleton<IFileFinder, FileSystemFinder>();
        services.TryAddSingleton<FileRiskAssessor>();
        services.TryAddSingleton<IRecycleBin, WindowsRecycleBin>();
        services.TryAddSingleton<IDocumentReader, TextDocumentReader>();
        services.TryAddSingleton<IPictureReader, GdiPictureReader>();
        services.TryAddSingleton<IClipboard, WindowsClipboard>();
        services.AddOptions<DesktopOptions>().BindConfiguration(DesktopOptions.SectionName);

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
        services.AddSingleton<IAssistantTool, LearnOwnerVoiceTool>();
        services.AddSingleton<IAssistantTool, SoftwareUpdatesTool>();
        services.AddSingleton<IAssistantTool, PlayMediaTool>();
        services.AddSingleton<IAssistantTool, ListWindowsTool>();
        services.AddSingleton<IAssistantTool, ReadAppTool>();
        services.AddSingleton<IAssistantTool, ClickElementTool>();
        services.AddSingleton<IAssistantTool, TypeTextTool>();
        services.AddSingleton<IAssistantTool, PressKeysTool>();
        services.AddSingleton<IAssistantTool, ScrollTool>();
        services.AddSingleton<IAssistantTool, LookAtScreenTool>();
        services.AddSingleton<IAssistantTool, ComputerInfoTool>();
        services.AddSingleton<IAssistantTool, FindFilesTool>();
        services.AddSingleton<IAssistantTool, OpenFileTool>();
        services.AddSingleton<IAssistantTool, ReadFileTool>();
        services.AddSingleton<IAssistantTool, DeleteFileTool>();
        services.AddSingleton<IAssistantTool, OpenSettingsTool>();
        services.AddSingleton<IAssistantTool, ClipboardTool>();

        return services;
    }
}
