using Jarvis.Actions.Settings;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Settings;

public sealed class OpenSettingsToolTests
{
    [Theory]
    [InlineData("bluetooth", "ms-settings:bluetooth")]
    [InlineData("windows_update", "ms-settings:windowsupdate")]
    [InlineData("startup_apps", "ms-settings:startupapps")]
    [InlineData("wifi", "ms-settings:network-wifi")]
    public async Task Opens_the_page_of_windows_settings_the_user_asked_for(string page, string uri)
    {
        var shell = new RecordingShell();

        await ToolRunner.RunAsync(new OpenSettingsTool(shell), $$"""{"page":"{{page}}"}""");

        Assert.Equal([uri], shell.Opened);
    }

    [Fact]
    public void Every_page_has_an_address() =>
        Assert.All(Enum.GetValues<SettingsPage>(), page => Assert.StartsWith("ms-settings:", OpenSettingsTool.UriOf(page)));
}
