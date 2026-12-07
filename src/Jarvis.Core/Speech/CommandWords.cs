using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace Jarvis.Core.Speech;

internal static partial class CommandWords
{
    private static readonly FrozenSet<string> Courtesy = FrozenSet.Create(
        StringComparer.Ordinal,
        "por", "favor", "porfa", "oye", "eh", "ok", "okay", "vale", "jarvis", "ya");

    public static IReadOnlyList<string> Of(string text) =>
        [.. Word().Matches(TextNormalization.WithoutAccents(text)).Select(match => match.Value)];

    public static string Essential(IEnumerable<string> words) => string.Join(' ', words.Where(word => !Courtesy.Contains(word)));

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
