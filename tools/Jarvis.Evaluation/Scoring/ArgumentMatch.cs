using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Jarvis.Core.Speech;

namespace Jarvis.Evaluation.Scoring;

internal static partial class ArgumentMatch
{
    private const char AlternativeSeparator = '|';

    public static bool Matches(string name, JsonElement expected, JsonElement arguments)
    {
        if (Find(arguments, name) is not { } actual)
            return expected.ValueKind == JsonValueKind.Null;

        return expected.ValueKind switch
        {
            JsonValueKind.String => MatchesText(expected.GetString() ?? string.Empty, Text(actual)),
            JsonValueKind.Number => decimal.TryParse(Text(actual), NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
                && number == expected.GetDecimal(),
            JsonValueKind.True or JsonValueKind.False => bool.TryParse(Text(actual), out var flag) && flag == expected.GetBoolean(),
            _ => JsonElement.DeepEquals(expected, actual),
        };
    }

    private static JsonElement? Find(JsonElement arguments, string name)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
            return null;

        foreach (var property in arguments.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                return property.Value.ValueKind == JsonValueKind.Null ? null : property.Value;
        }

        return null;
    }

    private static bool MatchesText(string expected, string actual)
    {
        var said = TextNormalization.WithoutAccents(actual);
        return expected
            .Split(AlternativeSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(option => Words(option).All(word => said.Contains(word, StringComparison.Ordinal)));
    }

    private static IEnumerable<string> Words(string text) =>
        Word().Matches(TextNormalization.WithoutAccents(text)).Select(match => match.Value);

    private static string Text(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
