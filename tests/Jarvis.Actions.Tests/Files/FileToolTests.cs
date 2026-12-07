using Jarvis.Actions.Files;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Files;

public sealed class FileToolTests : IDisposable
{
    private readonly TestFolders folders = new();
    private readonly RecordingShell shell = new();
    private readonly FakeRecycleBin recycleBin = new();

    [Fact]
    public async Task Lists_what_it_found_with_full_paths_newest_first()
    {
        var finder = new FakeFileFinder(
            new FoundFile(@"C:\Users\Diego\Documents\factura.pdf", false, 230 * 1024, new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero)),
            new FoundFile(@"C:\Users\Diego\Documents\Facturas", true, 0, new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero)));

        var result = await ToolRunner.RunAsync(new FindFilesTool(finder), """{"query":"factura"}""");

        Assert.StartsWith(@"Found 2: 1. C:\Users\Diego\Documents\factura.pdf (document, 230 KB, modified 2026-12-03", result);
        Assert.Contains(@"2. C:\Users\Diego\Documents\Facturas (folder, modified 2026-11-01", result);
    }

    [Fact]
    public async Task Says_when_there_are_more_matches_than_it_lists()
    {
        var many = Enumerable.Range(0, 12).Select(index => new FoundFile($@"C:\f{index}.txt", false, 1, DateTimeOffset.UnixEpoch)).ToArray();

        var result = await ToolRunner.RunAsync(new FindFilesTool(new FakeFileFinder(many)), """{"query":"f"}""");

        Assert.StartsWith("Found 10:", result);
        Assert.Contains("There are more matches", result);
    }

    [Fact]
    public async Task Opens_an_existing_file_without_asking()
    {
        var path = folders.File(@"Documents\factura.pdf");
        var confirmation = new ScriptedConfirmation(false);

        var result = await ToolRunner.RunAsync(new OpenFileTool(shell), Json(path), confirmation);

        Assert.Equal([path], shell.Opened);
        Assert.Empty(confirmation.Questions);
        Assert.Equal("Opened factura.pdf.", result);
    }

    [Fact]
    public async Task Asks_before_running_a_program()
    {
        var path = folders.File(@"Downloads\setup.exe");
        var confirmation = new ScriptedConfirmation(false);

        await ToolRunner.RunAsync(new OpenFileTool(shell), Json(path), confirmation);

        Assert.Equal(["«setup.exe» es un programa. ¿Lo ejecuto?"], confirmation.Questions);
        Assert.Empty(shell.Opened);
    }

    [Fact]
    public async Task Does_not_open_or_delete_what_does_not_exist()
    {
        var missing = Json(Path.Combine(folders.Root, "nada.txt"));

        Assert.StartsWith("Error", await ToolRunner.RunAsync(new OpenFileTool(shell), missing));
        Assert.StartsWith("Error", await ToolRunner.RunAsync(DeleteTool(), missing));
        Assert.Empty(shell.Opened);
        Assert.Empty(recycleBin.Recycled);
    }

    [Fact]
    public async Task Sends_a_personal_file_to_the_recycle_bin_after_the_user_confirms()
    {
        var path = folders.File(@"Documents\notas.txt");
        var confirmation = new ScriptedConfirmation(true);

        var result = await ToolRunner.RunAsync(DeleteTool(), Json(path), confirmation);

        Assert.Equal(["¿Mando «notas.txt» a la papelera?"], confirmation.Questions);
        Assert.Equal([path], recycleBin.Recycled);
        Assert.StartsWith("Sent notas.txt to the recycle bin", result);
    }

    [Fact]
    public async Task Warns_against_deleting_a_program_before_asking()
    {
        var path = folders.File(@"Downloads\juego.exe");
        var confirmation = new ScriptedConfirmation(false);

        var result = await ToolRunner.RunAsync(DeleteTool(), Json(path), confirmation);

        Assert.StartsWith("Te recomiendo no hacerlo: es un programa", Assert.Single(confirmation.Questions));
        Assert.Empty(recycleBin.Recycled);
        Assert.Contains("did not confirm", result);
    }

    [Fact]
    public async Task Asks_about_a_folder_and_everything_in_it()
    {
        var path = folders.Folder(@"Documents\Viejo");
        var confirmation = new ScriptedConfirmation(true);

        await ToolRunner.RunAsync(DeleteTool(), Json(path), confirmation);

        Assert.Equal(["¿Mando la carpeta «Viejo» con todo lo que contiene a la papelera?"], confirmation.Questions);
    }

    [Fact]
    public async Task Refuses_to_delete_a_main_folder_without_even_asking()
    {
        var confirmation = new ScriptedConfirmation(true);

        var result = await ToolRunner.RunAsync(DeleteTool(), Json(folders.Folder("Documents")), confirmation);

        Assert.StartsWith("Refused", result);
        Assert.Empty(confirmation.Questions);
        Assert.Empty(recycleBin.Recycled);
    }

    [Fact]
    public async Task Refuses_to_delete_for_good_when_there_is_no_recycle_bin()
    {
        recycleBin.Supported = false;

        var result = await ToolRunner.RunAsync(DeleteTool(), Json(folders.File(@"Documents\notas.txt")));

        Assert.Contains("no recycle bin", result);
        Assert.Empty(recycleBin.Recycled);
    }

    public void Dispose() => folders.Dispose();

    private DeleteFileTool DeleteTool() => new(new FileRiskAssessor(folders.Locations), recycleBin);

    private static string Json(string path) => $$"""{"path":"{{path.Replace(@"\", @"\\", StringComparison.Ordinal)}}"}""";
}
