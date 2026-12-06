using System.Collections.Frozen;
using System.Text.RegularExpressions;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Applications;

internal static partial class AppNameMatcher
{
    private const int ExactScore = 100;
    private const int ExtraWordPenalty = 10;
    private const int ApproximateWordPenalty = 5;
    private const int MinimumPrefixLength = 4;
    private const int MinimumFuzzyLength = 5;

    private static readonly FrozenSet<string> IgnoredWords = FrozenSet.Create(
        StringComparer.Ordinal, "el", "la", "los", "las", "de", "del", "the", "app", "aplicacion", "programa");

    private static readonly FrozenSet<string> UninstallerWords = FrozenSet.Create(
        StringComparer.Ordinal, "uninstall", "uninstaller", "desinstalar", "desinstalador");

    public static T? FindBest<T>(string query, IEnumerable<T> candidates, Func<T, string> nameOf)
        where T : class =>
        candidates
            .Select(candidate => (Candidate: candidate, Name: nameOf(candidate)))
            .Select(entry => (entry.Candidate, entry.Name, Score: Score(query, entry.Name)))
            .Where(entry => entry.Score is not null)
            .OrderByDescending(entry => entry.Score)
            .ThenBy(entry => entry.Name.Length)
            .Select(entry => entry.Candidate)
            .FirstOrDefault();

    public static IReadOnlyList<T> FindAllBest<T>(string query, IEnumerable<T> candidates, Func<T, IEnumerable<string>> namesOf)
    {
        var scored = candidates
            .Select(candidate => (Candidate: candidate, Score: namesOf(candidate).Max(name => Score(query, name))))
            .Where(entry => entry.Score is not null)
            .ToList();
        if (scored.Count == 0)
            return [];

        var best = scored.Max(entry => entry.Score);
        return [.. scored.Where(entry => entry.Score == best).Select(entry => entry.Candidate)];
    }

    public static int? Score(string query, string candidate)
    {
        var wanted = WordsOf(query);
        var offered = WordsOf(candidate);
        if (wanted.Length == 0 || offered.Length == 0)
            return null;
        if (offered.Any(UninstallerWords.Contains) && !wanted.Any(UninstallerWords.Contains))
            return null;
        if (string.Concat(wanted) == string.Concat(offered))
            return ExactScore;

        var used = new bool[offered.Length];
        var penalty = 0;
        foreach (var word in wanted)
        {
            var index = IndexOfMatchingWord(word, offered, used, out var approximate);
            if (index < 0)
                return null;

            used[index] = true;
            if (approximate)
                penalty += ApproximateWordPenalty;
        }

        var extraWords = offered.Where((word, index) => !used[index] && !word.All(char.IsAsciiDigit)).Count();
        return ExactScore - penalty - extraWords * ExtraWordPenalty;
    }

    private static int IndexOfMatchingWord(string word, string[] offered, bool[] used, out bool approximate)
    {
        approximate = false;
        var index = IndexOfUnused(offered, used, candidate => candidate == word);
        if (index >= 0)
            return index;

        approximate = true;
        return IndexOfUnused(offered, used, candidate => IsApproximately(word, candidate));
    }

    private static int IndexOfUnused(string[] words, bool[] used, Func<string, bool> matches)
    {
        for (var index = 0; index < words.Length; index++)
        {
            if (!used[index] && matches(words[index]))
                return index;
        }

        return -1;
    }

    private static bool IsApproximately(string word, string candidate) =>
        (word.Length >= MinimumPrefixLength && candidate.StartsWith(word, StringComparison.Ordinal))
        || (word.Length >= MinimumFuzzyLength && IsWithinOneEdit(word, candidate));

    private static bool IsWithinOneEdit(ReadOnlySpan<char> first, ReadOnlySpan<char> second)
    {
        if (Math.Abs(first.Length - second.Length) > 1)
            return false;

        var prefix = first.CommonPrefixLength(second);
        var firstRest = first[prefix..];
        var secondRest = second[prefix..];
        return firstRest.Length == secondRest.Length
            ? firstRest.Length == 0 || firstRest[1..].SequenceEqual(secondRest[1..])
            : firstRest.Length > secondRest.Length
                ? firstRest[1..].SequenceEqual(secondRest)
                : firstRest.SequenceEqual(secondRest[1..]);
    }

    private static string[] WordsOf(string text) =>
        [.. NonWordCharacters().Split(TextNormalization.WithoutAccents(text))
            .Where(word => word.Length > 0 && !IgnoredWords.Contains(word))];

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NonWordCharacters();
}
