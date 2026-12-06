using System.Text;
using System.Text.RegularExpressions;

namespace Jarvis.Core.Speech;

public static partial class SpokenText
{
    public static string Clean(string text)
    {
        var withoutMarkup = ListMarker().Replace(Markup().Replace(ReasoningTag().Replace(text, string.Empty), string.Empty), string.Empty);

        var builder = new StringBuilder(withoutMarkup.Length);
        foreach (var rune in withoutMarkup.EnumerateRunes())
        {
            if (!IsEmoji(rune))
                builder.Append(rune);
        }

        var cleaned = Whitespace().Replace(builder.ToString(), " ").Trim();
        return cleaned.Any(char.IsLetterOrDigit) ? cleaned : string.Empty;
    }

    private static bool IsEmoji(Rune rune) => rune.Value is
        (>= 0x1F000 and <= 0x1FAFF)
        or (>= 0x2600 and <= 0x27BF)
        or (>= 0x2B00 and <= 0x2BFF)
        or 0xFE0F or 0x200D
        or (>= 0xE0020 and <= 0xE007F);

    [GeneratedRegex(@"</?think>", RegexOptions.IgnoreCase)]
    private static partial Regex ReasoningTag();

    [GeneratedRegex(@"[*#`~]+")]
    private static partial Regex Markup();

    [GeneratedRegex(@"^\s*(?:[-•+]|\d{1,2}[.)])(?:\s+|\s*$)", RegexOptions.Multiline)]
    private static partial Regex ListMarker();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
