namespace Jarvis.Evaluation.Scoring;

internal sealed record Scorecard(
    int Cases,
    int Passed,
    double ToolF1,
    double StepF1,
    double ArgumentAccuracy,
    double? FirstWordsMedianSeconds,
    double? FirstWordsP95Seconds,
    double TotalMedianSeconds)
{
    public double PassRate => Cases == 0 ? 0 : (double)Passed / Cases;

    public static Scorecard From(IReadOnlyList<CaseResult> results)
    {
        var scores = results.Select(result => result.Score).ToList();
        var firstWords = results.Where(result => result.FirstWords is not null).Select(result => result.FirstWords!.Value.TotalSeconds).ToList();
        var totals = results.Select(result => result.Total.TotalSeconds).ToList();

        return new Scorecard(
            scores.Count,
            scores.Count(score => score.Passed),
            F1(scores.Sum(score => score.MatchedTools), scores.Sum(score => score.ExpectedTools), scores.Sum(score => score.CalledTools)),
            F1(scores.Sum(score => score.MatchedSteps), scores.Sum(score => score.ExpectedSteps), scores.Sum(score => score.CalledSteps)),
            Ratio(scores.Sum(score => score.MatchedArguments), scores.Sum(score => score.ExpectedArguments)),
            Percentile(firstWords, 0.5),
            Percentile(firstWords, 0.95),
            Percentile(totals, 0.5) ?? 0);
    }

    public static double F1(int matched, int expected, int called)
    {
        if (expected == 0 && called == 0)
            return 1;

        var precision = Ratio(matched, called);
        var recall = Ratio(matched, expected);
        return precision + recall == 0 ? 0 : 2 * precision * recall / (precision + recall);
    }

    private static double Ratio(int part, int whole) => whole == 0 ? 1 : (double)part / whole;

    private static double? Percentile(List<double> values, double share)
    {
        if (values.Count == 0)
            return null;

        values.Sort();
        var rank = (int)Math.Ceiling(share * values.Count) - 1;
        return values[Math.Clamp(rank, 0, values.Count - 1)];
    }
}
