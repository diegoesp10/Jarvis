using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Folders;

internal sealed record OpenFolderArguments([Description("The folder to open.")] PersonalFolder Folder);

internal sealed class OpenFolderTool(IShellLauncher shell) : AssistantTool<OpenFolderArguments>
{
    public override string Name => "open_folder";

    public override string Description => "Opens one of the user's folders in File Explorer.";

    protected override Task<string> ExecuteAsync(OpenFolderArguments args, ToolContext context, CancellationToken ct)
    {
        shell.Open(ShellLocationOf(args.Folder));
        return Task.FromResult($"Opened the {args.Folder} folder.");
    }

    private static string ShellLocationOf(PersonalFolder folder) => folder switch
    {
        PersonalFolder.Documents => "shell:Personal",
        PersonalFolder.Downloads => "shell:Downloads",
        PersonalFolder.Desktop => "shell:Desktop",
        PersonalFolder.Pictures => "shell:My Pictures",
        PersonalFolder.Music => "shell:My Music",
        PersonalFolder.Videos => "shell:My Video",
        PersonalFolder.Home => "shell:Profile",
        PersonalFolder.ThisPc => "shell:MyComputerFolder",
        _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, null),
    };
}
