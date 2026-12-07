namespace Jarvis.Actions.Updates;

internal static class WingetTable
{
    private const int MinimumSeparatorLength = 10;
    private const int RequiredColumns = 4;

    public static IReadOnlyList<PackageUpdate> Parse(string output)
    {
        var lines = output.Split('\n').Select(VisiblePart).ToList();
        var separator = lines.FindIndex(IsSeparator);
        if (separator < 1)
            return [];

        var columns = ColumnStartsOf(lines[separator - 1]);
        if (columns.Count < RequiredColumns)
            return [];

        List<PackageUpdate> updates = [];
        foreach (var line in lines.Skip(separator + 1))
        {
            if (ParseRow(line, columns) is not { } update)
                break;

            updates.Add(update);
        }

        return updates;
    }

    private static PackageUpdate? ParseRow(string line, IReadOnlyList<int> columns)
    {
        if (line.Length <= columns[3])
            return null;

        var id = Cell(line, columns, 1);
        if (id.Length == 0 || id.Contains(' ', StringComparison.Ordinal))
            return null;

        return new PackageUpdate(Cell(line, columns, 0), id, Cell(line, columns, 2), Cell(line, columns, 3));
    }

    private static string Cell(string line, IReadOnlyList<int> columns, int index)
    {
        var start = columns[index];
        var end = index + 1 < columns.Count ? Math.Min(columns[index + 1], line.Length) : line.Length;
        return line[start..end].Trim();
    }

    private static List<int> ColumnStartsOf(string header)
    {
        List<int> starts = [];
        for (var index = 0; index < header.Length; index++)
        {
            if (header[index] != ' ' && (index == 0 || header[index - 1] == ' '))
                starts.Add(index);
        }

        return starts;
    }

    private static bool IsSeparator(string line) =>
        line.Length >= MinimumSeparatorLength && line.All(character => character == '-');

    private static string VisiblePart(string line)
    {
        var trimmed = line.TrimEnd('\r');
        return trimmed[(trimmed.LastIndexOf('\r') + 1)..].TrimEnd();
    }
}
