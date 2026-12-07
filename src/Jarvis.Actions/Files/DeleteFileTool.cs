using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Files;

internal sealed record DeleteFileArguments([Description("The full path of the file or folder, as find_files returned it.")] string Path);

internal sealed class DeleteFileTool(FileRiskAssessor risks, IRecycleBin recycleBin) : AssistantTool<DeleteFileArguments>
{
    public override string Name => "delete_file";

    public override string Description =>
        "Sends a file or folder to the recycle bin, given its full path from find_files. It never deletes anything for good. "
        + "The tool itself warns about risky files and asks the user to confirm, so call it directly.";

    protected override async Task<string> ExecuteAsync(DeleteFileArguments args, ToolContext context, CancellationToken ct)
    {
        var isFolder = Directory.Exists(args.Path);
        if (!Path.IsPathFullyQualified(args.Path) || !(isFolder || File.Exists(args.Path)))
            return $"Error: {args.Path} does not exist. Use find_files to get the exact path.";

        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(args.Path));
        var risk = risks.Assess(args.Path);
        if (risk.Level == RiskLevel.Blocked)
            return $"Refused to delete {name}: {Explain(risk.Reason)}. Tell the user it is not safe, so it was left alone.";

        if (!recycleBin.CanRecycle(args.Path))
            return $"Refused to delete {name}: its drive has no recycle bin, so it would be lost for good.";

        if (!await context.Confirmation.ConfirmAsync(Question(name, isFolder, risk), ct))
            return $"The user did not confirm, so {name} was not deleted.";

        return await recycleBin.RecycleAsync(args.Path, ct)
            ? $"Sent {name} to the recycle bin; it can be restored from there.{(risk.Level == RiskLevel.High ? $" The user was warned that {Explain(risk.Reason)}." : string.Empty)}"
            : $"Windows could not send {name} to the recycle bin; it may be open in another app.";
    }

    private static string Question(string name, bool isFolder, FileRisk risk)
    {
        var target = isFolder ? $"la carpeta «{name}» con todo lo que contiene" : $"«{name}»";
        return risk.Level == RiskLevel.High
            ? $"Te recomiendo no hacerlo: {Warn(risk.Reason)}. ¿Mando {target} a la papelera de todos modos?"
            : $"¿Mando {target} a la papelera?";
    }

    private static string Warn(RiskReason reason) => reason switch
    {
        RiskReason.InstalledProgram => "forma parte de un programa instalado, que podría dejar de funcionar",
        RiskReason.ProgramData => "guarda datos o ajustes de programas instalados",
        _ => "es un programa o una pieza de un programa",
    };

    private static string Explain(RiskReason reason) => reason switch
    {
        RiskReason.WholeDrive => "it is a whole drive",
        RiskReason.WindowsSystem => "it is part of Windows itself and deleting it could stop the computer from starting",
        RiskReason.MainFolder => "it is one of the main folders of the user or of the system",
        RiskReason.InstalledProgram => "it belongs to an installed program, which could stop working",
        RiskReason.ProgramData => "it holds data or settings of installed programs",
        _ => "it is a program or part of one",
    };
}
