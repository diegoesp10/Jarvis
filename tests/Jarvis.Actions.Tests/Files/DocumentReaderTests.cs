using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text;
using Jarvis.Actions.Files;
using Jarvis.Actions.Imaging;

namespace Jarvis.Actions.Tests.Files;

public sealed class DocumentReaderTests : IDisposable
{
    private readonly TestFolders folders = new();
    private readonly TextDocumentReader documents = new();
    private readonly GdiPictureReader pictures = new();

    [Theory]
    [InlineData("notas.txt", true)]
    [InlineData("Informe.DOCX", true)]
    [InlineData("datos.csv", true)]
    [InlineData("foto.jpg", false)]
    [InlineData("setup.exe", false)]
    [InlineData("contrato.pdf", false)]
    public void Knows_which_documents_it_can_read(string name, bool readable) => Assert.Equal(readable, documents.CanRead(name));

    [Fact]
    public async Task Reads_utf8_text_with_accents()
    {
        var path = folders.File("notas.txt", "Reunión con Marta: añadir el presupuesto.");

        var document = await documents.ReadAsync(path, 100, TestContext.Current.CancellationToken);

        Assert.Equal(new DocumentText("Reunión con Marta: añadir el presupuesto.", Truncated: false), document);
    }

    [Fact]
    public async Task Falls_back_to_latin1_for_old_windows_text()
    {
        var path = Path.Combine(folders.Root, "antiguo.txt");
        await File.WriteAllBytesAsync(path, Encoding.Latin1.GetBytes("Cañón y acción"), TestContext.Current.CancellationToken);

        var document = await documents.ReadAsync(path, 100, TestContext.Current.CancellationToken);

        Assert.Equal("Cañón y acción", document.Text);
    }

    [Fact]
    public async Task Keeps_only_the_beginning_of_a_long_document()
    {
        var path = folders.File("largo.log", new string('a', 50));

        var document = await documents.ReadAsync(path, 20, TestContext.Current.CancellationToken);

        Assert.Equal(new DocumentText(new string('a', 20), Truncated: true), document);
    }

    [Fact]
    public async Task Refuses_binary_content_with_a_text_extension()
    {
        var path = Path.Combine(folders.Root, "raro.txt");
        await File.WriteAllBytesAsync(path, [0x4D, 0x5A, 0x00, 0x00, 0x03], TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(() => documents.ReadAsync(path, 100, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Reads_the_paragraphs_of_a_word_document()
    {
        var path = Path.Combine(folders.Root, "carta.docx");
        await WriteWordAsync(
            path,
            """<w:p><w:r><w:t>Hola</w:t></w:r><w:r><w:tab/><w:t xml:space="preserve">Diego</w:t></w:r></w:p><w:p><w:r><w:t>Segunda línea</w:t></w:r></w:p>""");

        var document = await documents.ReadAsync(path, 100, TestContext.Current.CancellationToken);

        Assert.Equal("Hola\tDiego\nSegunda línea", document.Text);
    }

    [Fact]
    public async Task Says_a_zip_without_a_body_is_not_a_word_document()
    {
        var path = Path.Combine(folders.Root, "falso.docx");
        await using (var archive = await ZipFile.OpenAsync(path, ZipArchiveMode.Create, TestContext.Current.CancellationToken))
            archive.CreateEntry("otra/cosa.xml");

        await Assert.ThrowsAsync<InvalidDataException>(() => documents.ReadAsync(path, 100, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Shrinks_a_big_photo_to_a_png_the_vision_model_can_take()
    {
        var path = Path.Combine(folders.Root, "playa.jpg");
        using (var photo = new Bitmap(4000, 3000))
            photo.Save(path, ImageFormat.Jpeg);

        var png = await pictures.ReadAsync(path, TestContext.Current.CancellationToken);

        using var decoded = Image.FromStream(new MemoryStream(png));
        Assert.Equal(ImageFormat.Png, decoded.RawFormat);
        Assert.Equal((PngEncoder.MaxSide, 960), (decoded.Width, decoded.Height));
    }

    [Fact]
    public async Task Says_when_a_picture_cannot_be_opened()
    {
        var path = folders.File("rota.png", "esto no es una imagen");

        await Assert.ThrowsAsync<InvalidDataException>(() => pictures.ReadAsync(path, TestContext.Current.CancellationToken));
    }

    public void Dispose() => folders.Dispose();

    private static async Task WriteWordAsync(string path, string body)
    {
        await using var archive = await ZipFile.OpenAsync(path, ZipArchiveMode.Create, TestContext.Current.CancellationToken);
        var entry = archive.CreateEntry("word/document.xml");
        await using var stream = await entry.OpenAsync(TestContext.Current.CancellationToken);
        await using var writer = new StreamWriter(stream, Encoding.UTF8);
        await writer.WriteAsync(
            $"""<?xml version="1.0" encoding="UTF-8"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>{body}</w:body></w:document>""");
    }
}
