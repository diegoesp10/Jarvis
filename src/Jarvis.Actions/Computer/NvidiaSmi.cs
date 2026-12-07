using System.Globalization;

namespace Jarvis.Actions.Computer;

internal static class NvidiaSmi
{
    public static readonly string[] Arguments =
        ["--query-gpu=name,utilization.gpu,memory.used,memory.total,temperature.gpu", "--format=csv,noheader,nounits"];

    private const ulong Mebibyte = 1024 * 1024;

    public static IReadOnlyList<GraphicsStatus> Parse(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(',', StringSplitOptions.TrimEntries))
            .Where(fields => fields.Length >= 5 && fields[0].Length > 0)
            .Select(fields => new GraphicsStatus(
                fields[0],
                Number(fields[1]),
                Number(fields[2]) is { } used ? (ulong)used * Mebibyte : null,
                Number(fields[3]) is { } total ? (ulong)total * Mebibyte : null,
                Number(fields[4]) is { } temperature ? (int)temperature : null)),
    ];

    private static double? Number(string field) =>
        double.TryParse(field, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
