using Jarvis.Actions.Folders;
using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Web;

namespace Jarvis.Actions.Tests.Web;

public sealed class WebToolTests
{
    private readonly RecordingShell shell = new();

    [Theory]
    [InlineData("youtube.com", "https://youtube.com/")]
    [InlineData("https://www.marca.com/futbol", "https://www.marca.com/futbol")]
    [InlineData("youtube", "https://youtube.com/")]
    [InlineData("netflix.com.", "https://netflix.com/")]
    [InlineData("http://localhost:8080", "http://localhost:8080/")]
    public async Task Opens_web_addresses_in_the_browser(string address, string expected)
    {
        await ToolRunner.RunAsync(new OpenWebsiteTool(shell), $$"""{"address":"{{address}}"}""");

        Assert.Equal([expected], shell.Opened);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/System32")]
    [InlineData("ftp://example.com")]
    [InlineData("   ")]
    public async Task Refuses_anything_that_is_not_a_web_page(string address)
    {
        var result = await ToolRunner.RunAsync(new OpenWebsiteTool(shell), $$"""{"address":"{{address}}"}""");

        Assert.Empty(shell.Opened);
        Assert.Contains("not a valid web address", result);
    }

    [Theory]
    [InlineData("""{"query":"tiempo en Madrid"}""", "https://www.google.com/search?q=tiempo%20en%20Madrid")]
    [InlineData("""{"query":"recetas & trucos","site":"youtube"}""", "https://www.youtube.com/results?search_query=recetas%20%26%20trucos")]
    public async Task Searches_with_an_escaped_query(string arguments, string expected)
    {
        await ToolRunner.RunAsync(new SearchWebTool(shell), arguments);

        Assert.Equal([expected], shell.Opened);
    }

    [Theory]
    [InlineData("downloads", "shell:Downloads")]
    [InlineData("this_pc", "shell:MyComputerFolder")]
    public async Task Opens_personal_folders_by_their_shell_name(string folder, string expected)
    {
        await ToolRunner.RunAsync(new OpenFolderTool(shell), $$"""{"folder":"{{folder}}"}""");

        Assert.Equal([expected], shell.Opened);
    }
}
