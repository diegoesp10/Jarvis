using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.RegularExpressions;

namespace Jarvis.Core.Speech;

public sealed partial class WakeWordMatcher
{
    private static readonly char[] Separators = [' ', ',', ';', ':', '.', '-'];

    private static readonly FrozenSet<string> Fillers = new[] { "oye", "hey", "ey", "eh", "hola", "buenas", "ok", "okay", "vale", "bueno" }
        .Select(PronunciationKey)
        .ToFrozenSet(StringComparer.Ordinal);

    private readonly string[] keys;

    public WakeWordMatcher(IEnumerable<string> wakeWords)
    {
        ArgumentNullException.ThrowIfNull(wakeWords);

        keys = [.. wakeWords.Select(PronunciationKey).Where(key => key.Length > 0).Distinct()];
        if (keys.Length == 0)
            throw new ArgumentException("At least one wake word is required.", nameof(wakeWords));
        if (keys.Any(key => Word().Match(key).Length != key.Length))
            throw new ArgumentException("Each wake word must be a single word.", nameof(wakeWords));
    }

    public bool TryMatch(string transcript, [NotNullWhen(true)] out string? request)
    {
        ArgumentNullException.ThrowIfNull(transcript);

        foreach (Match word in Word().Matches(transcript))
        {
            var key = PronunciationKey(word.Value);
            if (!keys.Any(wakeKey => IsWithinOneEdit(key, wakeKey)))
                continue;

            var before = transcript[..word.Index].TrimEnd(Separators);
            var after = transcript[(word.Index + word.Length)..].TrimStart(Separators);
            if (IsOnlyFillers(before))
                before = string.Empty;

            var joined = before.Length > 0 && after.Length > 0 && char.IsLetterOrDigit(after[0])
                ? $"{before} {after}"
                : before + after;
            request = IsOnlyFillers(joined) ? string.Empty : joined.Trim();
            return true;
        }

        request = null;
        return false;
    }

    private static bool IsOnlyFillers(string text) =>
        Word().Matches(text).All(word => Fillers.Contains(PronunciationKey(word.Value)));

    private static string PronunciationKey(string word)
    {
        var builder = new StringBuilder(word.Length);
        foreach (var c in TextNormalization.WithoutAccents(word))
        {
            var sound = c switch
            {
                'v' => 'b',
                'y' => 'j',
                'z' => 's',
                _ => c,
            };
            if (sound == 'h' && builder.Length > 0 && builder[^1] == 's')
                continue;

            if (builder.Length == 0 || builder[^1] != sound)
                builder.Append(sound);
        }

        return builder.ToString().Trim();
    }

    private static bool IsWithinOneEdit(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        if (Math.Abs(a.Length - b.Length) > 1)
            return false;

        var common = a.CommonPrefixLength(b);
        if (common == a.Length && common == b.Length)
            return true;

        return a.Length.CompareTo(b.Length) switch
        {
            0 => a[(common + 1)..].SequenceEqual(b[(common + 1)..]),
            > 0 => a[(common + 1)..].SequenceEqual(b[common..]),
            _ => a[common..].SequenceEqual(b[(common + 1)..]),
        };
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
