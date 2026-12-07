using System.Text.Json;
using Jarvis.Evaluation.Cases;

namespace Jarvis.Evaluation.Scoring;

internal static class CaseScorer
{
    private static readonly Dictionary<string, JsonElement> NoArguments = [];

    public static CaseScore Score(EvaluationCase evaluationCase, IReadOnlyList<ToolCall> calls, bool failed)
    {
        var expected = evaluationCase.Expect.Select(call => call.Tool).ToList();
        var scored = calls.Where(call => IsScored(call, evaluationCase, expected)).ToList();
        var called = scored.Select(call => call.Tool).ToList();
        var expectedSteps = Steps(expected);
        var calledSteps = Steps(called);
        var arguments = MatchInOrder(evaluationCase.Expect, scored);
        var forbidden = evaluationCase.Forbid is { } forbid && calls.Any(call => forbid.Contains(call.Tool, StringComparer.Ordinal));

        return new CaseScore(
            expected.Count,
            called.Count,
            Overlap(expected, called),
            expectedSteps.Count,
            calledSteps.Count,
            Overlap(expectedSteps, calledSteps),
            arguments.Expected,
            arguments.Matched,
            Passed: !failed && arguments.AllFound && !forbidden && (expected.Count > 0 || called.Count == 0));
    }

    private static bool IsScored(ToolCall call, EvaluationCase evaluationCase, List<string> expected) =>
        evaluationCase.Allow is not { } allow
        || !allow.Contains(call.Tool, StringComparer.Ordinal)
        || expected.Contains(call.Tool, StringComparer.Ordinal);

    private static List<string> Steps(List<string> tools) => [.. tools.Zip(tools.Skip(1), (from, to) => $"{from} > {to}")];

    private static int Overlap(List<string> expected, List<string> called)
    {
        var left = called.CountBy(tool => tool, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal);
        var matched = 0;
        foreach (var tool in expected)
        {
            if (left.TryGetValue(tool, out var count) && count > 0)
            {
                left[tool] = count - 1;
                matched++;
            }
        }

        return matched;
    }

    private static (int Expected, int Matched, bool AllFound) MatchInOrder(IReadOnlyList<ExpectedCall> expect, List<ToolCall> calls)
    {
        var (cursor, expectedArguments, matchedArguments, allFound) = (0, 0, 0, true);
        foreach (var call in expect)
        {
            var arguments = call.Arguments ?? NoArguments;
            expectedArguments += arguments.Count;

            var index = Find(calls, cursor, call.Tool, arguments, withArguments: true);
            if (index < 0)
                index = Find(calls, cursor, call.Tool, arguments, withArguments: false);

            if (index < 0)
            {
                allFound = false;
                continue;
            }

            var matched = arguments.Count(argument => ArgumentMatch.Matches(argument.Key, argument.Value, calls[index].Arguments));
            matchedArguments += matched;
            allFound &= matched == arguments.Count;
            cursor = index + 1;
        }

        return (expectedArguments, matchedArguments, allFound);
    }

    private static int Find(
        List<ToolCall> calls,
        int start,
        string tool,
        IReadOnlyDictionary<string, JsonElement> arguments,
        bool withArguments)
    {
        for (var index = start; index < calls.Count; index++)
        {
            if (calls[index].Tool == tool
                && (!withArguments || arguments.All(argument => ArgumentMatch.Matches(argument.Key, argument.Value, calls[index].Arguments))))
            {
                return index;
            }
        }

        return -1;
    }
}
