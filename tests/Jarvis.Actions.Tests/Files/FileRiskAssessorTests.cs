using Jarvis.Actions.Files;

namespace Jarvis.Actions.Tests.Files;

public sealed class FileRiskAssessorTests : IDisposable
{
    private readonly TestFolders folders = new();
    private readonly FileRiskAssessor assessor;

    public FileRiskAssessorTests() => assessor = new FileRiskAssessor(folders.Locations);

    [Theory]
    [InlineData(@"C:\", "Blocked", "WholeDrive")]
    [InlineData(@"D:\", "Blocked", "WholeDrive")]
    [InlineData(@"C:\Windows\System32\drivers\etc\hosts", "Blocked", "WindowsSystem")]
    [InlineData(@"C:\Windows", "Blocked", "WindowsSystem")]
    [InlineData(@"C:\Program Files", "Blocked", "MainFolder")]
    [InlineData(@"C:\Users\Diego", "Blocked", "MainFolder")]
    [InlineData(@"C:\Program Files\Ollama\ollama.exe", "High", "InstalledProgram")]
    [InlineData(@"C:\Program Files (x86)\Steam", "High", "InstalledProgram")]
    [InlineData(@"C:\ProgramData\Microsoft\cache.db", "High", "ProgramData")]
    [InlineData(@"C:\Users\Diego\AppData\Roaming\Code\settings.json", "High", "ProgramData")]
    [InlineData(@"D:\juegos\setup.exe", "High", "ProgramFile")]
    [InlineData(@"C:\Users\Diego\Desktop\notas.txt", "Normal", "None")]
    public void Judges_how_risky_it_is_to_delete_a_path(string path, string level, string reason) =>
        Assert.Equal(new FileRisk(Enum.Parse<RiskLevel>(level), Enum.Parse<RiskReason>(reason)), assessor.Assess(path));

    [Fact]
    public void Never_deletes_one_of_the_users_main_folders()
    {
        var documents = folders.Locations.Personal[Jarvis.Actions.Folders.PersonalFolder.Documents];

        Assert.Equal(new FileRisk(RiskLevel.Blocked, RiskReason.MainFolder), assessor.Assess(documents + Path.DirectorySeparatorChar));
        Assert.Equal(FileRisk.Normal, assessor.Assess(Path.Combine(documents, "factura.pdf")));
    }

    public void Dispose() => folders.Dispose();
}
