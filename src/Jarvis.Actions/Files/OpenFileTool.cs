using System.Collections.Frozen;
using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Files;

internal sealed record OpenFileArguments([Description("The full path of the file or folder, as find_files returned it.")] string Path);

internal sealed class OpenFileTool(IShellLauncher shell) : AssistantTool<OpenFileArguments>
{
    private static readonly FrozenSet<string> Runnable = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, ".exe", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".reg", ".scr", ".com");

    public override string Name => "open_file";

    public override string Description =>
        "Opens a file with its usual app, or a folder in File Explorer, given its full path from find_files.";

    protected override async Task<string> ExecuteAsync(OpenFileArguments args, ToolContext context, CancellationToken ct)
    {
        if (!System.IO.Path.IsPathFullyQualified(args.Path) || !(File.Exists(args.Path) || Directory.Exists(args.Path)))
            return $"Error: {args.Path} does not exist. Use find_files to get the exact path.";

        var name = System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(args.Path));
        if (Runnable.Contains(System.IO.Path.GetExtension(args.Path))
            && !await context.Confirmation.ConfirmAsync($"«{name}» es un programa. ¿Lo ejecuto?", ct))
        {
            return $"The user did not confirm, so {name} was not run.";
        }

        shell.Open(args.Path);
        return $"Opened {name}.";
    }
}
