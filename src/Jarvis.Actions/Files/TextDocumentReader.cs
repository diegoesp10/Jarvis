using System.Collections.Frozen;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Jarvis.Actions.Files;

internal sealed class TextDocumentReader : IDocumentReader
{
    private const string WordExtension = ".docx";
    private const string WordBody = "word/document.xml";
    private const string WordNamespace = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private const char Undecodable = '�';

    private static readonly FrozenSet<string> PlainText = FrozenSet.Create(
        StringComparer.OrdinalIgnoreCase,
        ".txt", ".md", ".markdown", ".csv", ".tsv", ".json", ".xml", ".yaml", ".yml", ".ini", ".cfg", ".conf", ".toml", ".log",
        ".html", ".htm", ".srt", ".vtt", ".cs", ".py", ".js", ".ts", ".java", ".c", ".cpp", ".h", ".sql", ".ps1", ".bat",
        ".cmd", ".sh", ".css");

    private static readonly XmlReaderSettings WordXml = new() { Async = true, DtdProcessing = DtdProcessing.Prohibit };

    public bool CanRead(string path) => IsWord(path) || PlainText.Contains(Path.GetExtension(path));

    public Task<DocumentText> ReadAsync(string path, int maxCharacters, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCharacters);

        return IsWord(path) ? ReadWordAsync(path, maxCharacters, ct) : ReadPlainTextAsync(path, maxCharacters, ct);
    }

    private static bool IsWord(string path) => Path.GetExtension(path).Equals(WordExtension, StringComparison.OrdinalIgnoreCase);

    private static async Task<DocumentText> ReadPlainTextAsync(string path, int maxCharacters, CancellationToken ct)
    {
        var text = await ReadPrefixAsync(path, Encoding.UTF8, maxCharacters + 1, ct);
        if (text.Contains(Undecodable, StringComparison.Ordinal))
            text = await ReadPrefixAsync(path, Encoding.Latin1, maxCharacters + 1, ct);

        if (text.Contains('\0', StringComparison.Ordinal))
            throw new InvalidDataException($"{Path.GetFileName(path)} is not a text file.");

        return Limit(text, maxCharacters);
    }

    private static async Task<string> ReadPrefixAsync(string path, Encoding encoding, int length, CancellationToken ct)
    {
        using var reader = new StreamReader(path, encoding, detectEncodingFromByteOrderMarks: true);
        var buffer = new char[length];
        var read = await reader.ReadBlockAsync(buffer.AsMemory(), ct);
        return new string(buffer, 0, read);
    }

    private static async Task<DocumentText> ReadWordAsync(string path, int maxCharacters, CancellationToken ct)
    {
        await using var archive = await ZipFile.OpenReadAsync(path, ct);
        var body = archive.GetEntry(WordBody) ?? throw new InvalidDataException($"{Path.GetFileName(path)} is not a Word document.");
        await using var stream = await body.OpenAsync(ct);
        using var xml = XmlReader.Create(stream, WordXml);

        var text = new StringBuilder();
        var hasNode = await xml.ReadAsync();
        while (hasNode && text.Length <= maxCharacters)
        {
            if (xml is { NodeType: XmlNodeType.Element, LocalName: "t", NamespaceURI: WordNamespace })
            {
                text.Append(await xml.ReadElementContentAsStringAsync());
                hasNode = !xml.EOF;
                continue;
            }

            text.Append(Separator(xml));
            hasNode = await xml.ReadAsync();
        }

        return Limit(text.ToString(), maxCharacters);
    }

    private static string Separator(XmlReader xml) =>
        xml.NamespaceURI != WordNamespace
            ? string.Empty
            : (xml.NodeType, xml.LocalName) switch
            {
                (XmlNodeType.Element, "tab") => "\t",
                (XmlNodeType.Element, "br" or "cr") => "\n",
                (XmlNodeType.EndElement, "p") => "\n",
                _ => string.Empty,
            };

    private static DocumentText Limit(string text, int maxCharacters)
    {
        var trimmed = text.Trim();
        return trimmed.Length > maxCharacters
            ? new DocumentText(trimmed[..maxCharacters], Truncated: true)
            : new DocumentText(trimmed, Truncated: false);
    }
}
