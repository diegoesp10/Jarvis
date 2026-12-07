using Jarvis.Actions.Power;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Power;

public sealed class ShutdownRiskDetectorTests
{
    [Theory]
    [InlineData("*Sin título: Bloc de notas", true)]
    [InlineData("● VoicePipeline.cs - Jarvis - Visual Studio Code", true)]
    [InlineData("informe.txt* - Notepad++", true)]
    [InlineData("Sin título - Paint", false)]
    [InlineData("Spotify Premium", false)]
    [InlineData("C++ * operators - Google Chrome", false)]
    public void Spots_windows_with_unsaved_changes_by_their_title(string title, bool expected) =>
        Assert.Equal(expected, ShutdownRiskDetector.HasUnsavedChanges(title));

    [Fact]
    public void Reports_unsaved_apps_running_installers_and_windows_updates_once_each()
    {
        var risks = ShutdownRiskDetector.Find(
            [
                TestWindows.Of("Bloc de notas", "notepad", "*notas.txt: Bloc de notas"),
                TestWindows.Of("Bloc de notas", "notepad", "*lista.txt: Bloc de notas"),
                TestWindows.Of("Spotify", "Spotify", "Spotify Premium"),
            ],
            ["explorer", "msiexec", "msiexec", "SetupWizard", "TiWorker", "chrome"]);

        Assert.Equal(
            [
                new ShutdownRisk(ShutdownRiskKind.UnsavedWork, "Bloc de notas"),
                new ShutdownRisk(ShutdownRiskKind.Installing, "msiexec"),
                new ShutdownRisk(ShutdownRiskKind.Installing, "SetupWizard"),
                new ShutdownRisk(ShutdownRiskKind.UpdatingWindows, "TiWorker"),
            ],
            risks);
    }
}
