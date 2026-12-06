using Jarvis.Actions.Applications;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Applications;

public sealed class ApplicationToolTests
{
    [Fact]
    public async Task Opens_the_matching_app_through_the_apps_folder()
    {
        var shell = new RecordingShell();
        var tool = new OpenApplicationTool(new FakeCatalog("Google Chrome", "Spotify"), shell);

        var result = await ToolRunner.RunAsync(tool, """{"name":"spotify"}""");

        Assert.Equal([@"shell:AppsFolder\Spotify.Id"], shell.Opened);
        Assert.Equal("Opened Spotify.", result);
    }

    [Fact]
    public async Task Does_not_open_anything_when_no_app_matches()
    {
        var shell = new RecordingShell();
        var tool = new OpenApplicationTool(new FakeCatalog("Google Chrome"), shell);

        var result = await ToolRunner.RunAsync(tool, """{"name":"photoshop"}""");

        Assert.Empty(shell.Opened);
        Assert.Contains("No installed application", result);
    }

    [Fact]
    public async Task Closes_every_window_of_the_best_match_and_nothing_else()
    {
        var running = new FakeRunningApps(
            new RunningApp(1, "Google Chrome", ["chrome", "Google Chrome", "Google Chrome"]),
            new RunningApp(2, "Google Chrome", ["chrome", "Google Chrome", "Google Chrome"]),
            new RunningApp(3, "Microsoft Word", ["WINWORD", "Microsoft Word", "Word"]),
            new RunningApp(4, "Bloc de notas", ["Notepad", "Notepad", "Bloc de notas"]));
        var tool = new CloseApplicationTool(running);

        var result = await ToolRunner.RunAsync(tool, """{"name":"chrome"}""");

        Assert.Equal([1, 2], running.Closed);
        Assert.Equal("Asked Google Chrome to close.", result);
    }

    [Fact]
    public async Task Window_titles_do_not_make_other_apps_match()
    {
        var running = new FakeRunningApps(
            new RunningApp(1, "Google Chrome", ["chrome", "Google Chrome", "Google Chrome"]));
        var tool = new CloseApplicationTool(running);

        var result = await ToolRunner.RunAsync(tool, """{"name":"word"}""");

        Assert.Empty(running.Closed);
        Assert.Contains("No open application", result);
    }
}
