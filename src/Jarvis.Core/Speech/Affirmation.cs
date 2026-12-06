using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace Jarvis.Core.Speech;

public static partial class Affirmation
{
    private static readonly FrozenSet<string> Yes = FrozenSet.Create(
        StringComparer.Ordinal,
        "si", "claro", "vale", "adelante", "hazlo", "confirmo", "confirmado", "venga", "dale", "ok", "okay",
        "afirmativo", "correcto", "acuerdo", "supuesto", "yes");

    private static readonly FrozenSet<string> No = FrozenSet.Create(
        StringComparer.Ordinal,
        "no", "nunca", "cancela", "cancelar", "cancelalo", "espera", "detente", "negativo");

    public static bool IsYes(string answer)
    {
        ArgumentNullException.ThrowIfNull(answer);

        var words = Word().Matches(TextNormalization.WithoutAccents(answer)).Select(match => match.Value).ToList();
        return !words.Any(No.Contains) && words.Any(Yes.Contains);
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
