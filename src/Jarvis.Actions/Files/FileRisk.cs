using System.Collections.Frozen;

namespace Jarvis.Actions.Files;

internal enum RiskLevel
{
    Normal,
    High,
    Blocked,
}

internal enum RiskReason
{
    None,
    WholeDrive,
    WindowsSystem,
    MainFolder,
    InstalledProgram,
    ProgramData,
    ProgramFile,
}

internal sealed record FileRisk(RiskLevel Level, RiskReason Reason)
{
    public static readonly FileRisk Normal = new(RiskLevel.Normal, RiskReason.None);
}

internal sealed class FileRiskAssessor(SystemLocations locations)
{
    private static readonly FrozenSet<string> ProgramExtensions = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase, ".exe", ".dll", ".sys", ".msi", ".drv", ".ocx", ".cpl", ".bat", ".cmd", ".ps1", ".com", ".scr");

    public FileRisk Assess(string path)
    {
        if (PathRules.IsDriveRoot(path))
            return new FileRisk(RiskLevel.Blocked, RiskReason.WholeDrive);

        if (PathRules.IsSameOrWithin(path, locations.Windows))
            return new FileRisk(RiskLevel.Blocked, RiskReason.WindowsSystem);

        if (locations.MainFolders.Any(folder => PathRules.IsSame(path, folder)))
            return new FileRisk(RiskLevel.Blocked, RiskReason.MainFolder);

        if (locations.ProgramFiles.Any(folder => PathRules.IsWithin(path, folder)))
            return new FileRisk(RiskLevel.High, RiskReason.InstalledProgram);

        if (PathRules.IsWithin(path, locations.ProgramData) || locations.AppData.Any(folder => PathRules.IsWithin(path, folder)))
            return new FileRisk(RiskLevel.High, RiskReason.ProgramData);

        return ProgramExtensions.Contains(Path.GetExtension(path))
            ? new FileRisk(RiskLevel.High, RiskReason.ProgramFile)
            : FileRisk.Normal;
    }
}
