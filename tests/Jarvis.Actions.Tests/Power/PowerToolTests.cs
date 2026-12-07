using Jarvis.Actions.Power;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Power;

public sealed class PowerToolTests
{
    private readonly RecordingPowerControl power = new();
    private readonly FakeShutdownRisks risks = new();

    [Theory]
    [InlineData("shutdown", PowerTool.ShutdownQuestion, "shutdown 10")]
    [InlineData("restart", PowerTool.RestartQuestion, "restart 10")]
    public async Task Shuts_down_or_restarts_only_after_the_user_confirms(string action, string question, string call)
    {
        var confirmation = new ScriptedConfirmation(true);

        await ToolRunner.RunAsync(new PowerTool(power, risks), $$"""{"action":"{{action}}"}""", confirmation);

        Assert.Equal([question], confirmation.Questions);
        Assert.Equal([call], power.Calls);
    }

    [Theory]
    [InlineData("shutdown")]
    [InlineData("restart")]
    public async Task Does_nothing_when_the_user_says_no(string action)
    {
        var result = await ToolRunner.RunAsync(new PowerTool(power, risks), $$"""{"action":"{{action}}"}""", new ScriptedConfirmation(false));

        Assert.Empty(power.Calls);
        Assert.Contains("did not confirm", result);
    }

    [Fact]
    public async Task Recommends_not_shutting_down_while_there_is_unsaved_work_or_an_install()
    {
        risks.Found.AddRange(
        [
            new ShutdownRisk(ShutdownRiskKind.UnsavedWork, "Bloc de notas"),
            new ShutdownRisk(ShutdownRiskKind.UnsavedWork, "Visual Studio Code"),
            new ShutdownRisk(ShutdownRiskKind.Installing, "msiexec"),
        ]);
        var confirmation = new ScriptedConfirmation(true);

        var result = await ToolRunner.RunAsync(new PowerTool(power, risks), """{"action":"shutdown"}""", confirmation);

        Assert.Equal(
            ["Te recomiendo no apagarlo todavía: Bloc de notas y Visual Studio Code tienen cambios sin guardar y se está instalando algo (msiexec). ¿Quieres apagarlo de todos modos?"],
            confirmation.Questions);
        Assert.Equal(["shutdown 10"], power.Calls);
        Assert.Contains("The user was warned about: Bloc de notas has unsaved changes", result);
    }

    [Fact]
    public async Task Warns_before_restarting_during_a_windows_update()
    {
        risks.Found.Add(new ShutdownRisk(ShutdownRiskKind.UpdatingWindows, "TiWorker"));
        var confirmation = new ScriptedConfirmation(false);

        await ToolRunner.RunAsync(new PowerTool(power, risks), """{"action":"restart"}""", confirmation);

        Assert.Equal(
            ["Te recomiendo no reiniciarlo todavía: Windows está instalando actualizaciones. ¿Quieres reiniciarlo de todos modos?"],
            confirmation.Questions);
        Assert.Empty(power.Calls);
    }

    [Fact]
    public async Task Sleep_needs_no_confirmation()
    {
        var confirmation = new ScriptedConfirmation(false);

        await ToolRunner.RunAsync(new PowerTool(power, risks), """{"action":"sleep"}""", confirmation);

        Assert.Empty(confirmation.Questions);
        Assert.Equal(["sleep 5"], power.Calls);
    }

    [Theory]
    [InlineData(true, "Cancelled")]
    [InlineData(false, "Nothing was pending")]
    public async Task Cancel_reports_whether_something_was_pending(bool pending, string expected)
    {
        power.HasPending = pending;

        var result = await ToolRunner.RunAsync(new PowerTool(power, risks), """{"action":"cancel"}""");

        Assert.StartsWith(expected, result);
    }

    [Fact]
    public async Task Locks_the_computer()
    {
        await ToolRunner.RunAsync(new LockComputerTool(power), "{}");

        Assert.Equal(["lock"], power.Calls);
    }
}
