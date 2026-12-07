using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Updates;

namespace Jarvis.Actions.Tests.Updates;

public sealed class SoftwareUpdatesToolTests
{
    private static readonly PackageUpdate Chrome = new("Google Chrome", "Google.Chrome", "140.0", "141.0");
    private static readonly PackageUpdate Spotify = new("Spotify", "Spotify.Spotify", "1.2", "1.3");

    private readonly RecordingShell shell = new();

    [Fact]
    public async Task Lists_the_apps_with_updates()
    {
        var packages = new FakePackageManager(Chrome, Spotify);

        var result = await ToolRunner.RunAsync(new SoftwareUpdatesTool(packages, shell), """{"action":"check_apps"}""");

        Assert.Equal("2 apps have updates: Google Chrome 140.0 -> 141.0; Spotify 1.2 -> 1.3.", result);
        Assert.Empty(packages.Upgraded);
    }

    [Fact]
    public async Task Updates_every_app_only_after_the_user_confirms()
    {
        var packages = new FakePackageManager(Chrome, Spotify);
        var confirmation = new ScriptedConfirmation(true);

        await ToolRunner.RunAsync(new SoftwareUpdatesTool(packages, shell), """{"action":"update_apps"}""", confirmation);

        Assert.Equal(["¿Actualizo las 2 aplicaciones que tienen actualización?"], confirmation.Questions);
        Assert.Equal([null], packages.Upgraded);
    }

    [Fact]
    public async Task Updates_only_the_app_the_user_named()
    {
        var packages = new FakePackageManager(Chrome, Spotify);
        var confirmation = new ScriptedConfirmation(true);

        await ToolRunner.RunAsync(new SoftwareUpdatesTool(packages, shell), """{"action":"update_apps","app":"chrome"}""", confirmation);

        Assert.Equal(["¿Actualizo Google Chrome?"], confirmation.Questions);
        Assert.Equal([Chrome], packages.Upgraded);
    }

    [Fact]
    public async Task Installs_nothing_when_the_user_says_no()
    {
        var packages = new FakePackageManager(Chrome);

        var result = await ToolRunner.RunAsync(
            new SoftwareUpdatesTool(packages, shell),
            """{"action":"update_apps"}""",
            new ScriptedConfirmation(false));

        Assert.Empty(packages.Upgraded);
        Assert.Contains("did not confirm", result);
    }

    [Fact]
    public async Task Does_not_ask_when_the_named_app_has_no_update()
    {
        var packages = new FakePackageManager(Chrome);
        var confirmation = new ScriptedConfirmation(true);

        var result = await ToolRunner.RunAsync(new SoftwareUpdatesTool(packages, shell), """{"action":"update_apps","app":"word"}""", confirmation);

        Assert.Empty(confirmation.Questions);
        Assert.Empty(packages.Upgraded);
        Assert.StartsWith("No update is available for 'word'", result);
    }

    [Fact]
    public async Task Opens_windows_update_to_check_for_windows_updates()
    {
        await ToolRunner.RunAsync(new SoftwareUpdatesTool(new FakePackageManager(), shell), """{"action":"check_windows"}""");

        Assert.Equal([SoftwareUpdatesTool.WindowsUpdateUri], shell.Opened);
    }
}
