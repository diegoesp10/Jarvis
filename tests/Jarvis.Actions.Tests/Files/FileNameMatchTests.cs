using Jarvis.Actions.Files;

namespace Jarvis.Actions.Tests.Files;

public sealed class FileNameMatchTests
{
    [Theory]
    [InlineData("factura", "Factura Luz Octubre.pdf", true)]
    [InlineData("factura luz", "Factura Luz Octubre.pdf", true)]
    [InlineData("factura agua", "Factura Luz Octubre.pdf", false)]
    [InlineData("canción", "cancion favorita.mp3", true)]
    [InlineData("CV", "cv_diego_2026.docx", true)]
    public void Needs_every_word_of_the_query_in_the_name_ignoring_case_and_accents(string query, string name, bool expected) =>
        Assert.Equal(expected, FileNameMatch.Matches(name, FileNameMatch.Words(query)));

    [Theory]
    [InlineData("informe.PDF", false, "Document", true)]
    [InlineData("playa.jpg", false, "Image", true)]
    [InlineData("playa.jpg", false, "Video", false)]
    [InlineData("Fotos", true, "Folder", true)]
    [InlineData("Fotos", true, "Image", false)]
    [InlineData("anything.xyz", false, "Any", true)]
    public void Tells_the_kind_of_a_file_by_its_extension(string name, bool isFolder, string kind, bool expected) =>
        Assert.Equal(expected, FileNameMatch.IsKind(name, isFolder, Enum.Parse<FileKind>(kind)));
}
