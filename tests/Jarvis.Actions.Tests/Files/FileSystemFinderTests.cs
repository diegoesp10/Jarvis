using Jarvis.Actions.Files;
using Jarvis.Actions.Folders;

namespace Jarvis.Actions.Tests.Files;

public sealed class FileSystemFinderTests : IDisposable
{
    private readonly TestFolders folders = new();
    private readonly FileSystemFinder finder;

    public FileSystemFinderTests()
    {
        finder = new FileSystemFinder(folders.Locations);
        folders.File(@"Documents\Factura Luz Octubre.pdf");
        folders.File(@"Documents\2026\factura agua.PDF");
        folders.File(@"Documents\proyecto\node_modules\factura.pdf");
        folders.File(@"Documents\notas factura.txt");
        folders.Folder(@"Documents\Facturas");
        folders.File(@"Pictures\foto playa.jpg");
    }

    [Fact]
    public async Task Finds_documents_by_name_in_every_personal_folder_but_skips_build_and_package_folders()
    {
        var search = await finder.FindAsync("factura", FileKind.Document, null, TestContext.Current.CancellationToken);

        Assert.True(search.Complete);
        Assert.Equal(
            ["factura agua.PDF", "Factura Luz Octubre.pdf", "notas factura.txt"],
            search.Files.Select(file => Path.GetFileName(file.Path)).Order(StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Finds_folders_when_asked_for_one()
    {
        var search = await finder.FindAsync("facturas", FileKind.Folder, null, TestContext.Current.CancellationToken);

        var folder = Assert.Single(search.Files);
        Assert.True(folder.IsFolder);
        Assert.EndsWith("Facturas", folder.Path);
    }

    [Fact]
    public async Task Searches_only_the_folder_the_user_named_ignoring_accents()
    {
        var inPictures = await finder.FindAsync("fotó", FileKind.Any, PersonalFolder.Pictures, TestContext.Current.CancellationToken);
        var inDocuments = await finder.FindAsync("foto", FileKind.Any, PersonalFolder.Documents, TestContext.Current.CancellationToken);

        Assert.EndsWith("foto playa.jpg", Assert.Single(inPictures.Files).Path);
        Assert.Empty(inDocuments.Files);
    }

    public void Dispose() => folders.Dispose();
}
