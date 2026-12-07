using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Tests.Scoring;

public sealed class ScorecardTests
{
    [Theory]
    [InlineData(0, 0, 0, 1.0)]
    [InlineData(2, 2, 2, 1.0)]
    [InlineData(1, 2, 2, 0.5)]
    [InlineData(2, 2, 4, 2.0 / 3)]
    [InlineData(0, 2, 0, 0.0)]
    public void F1_balances_precision_and_recall(int matched, int expected, int called, double f1) =>
        Assert.Equal(f1, Scorecard.F1(matched, expected, called), precision: 6);

    [Fact]
    public void Adds_up_every_case_before_scoring()
    {
        var scorecard = Scorecard.From(
        [
            Result(new CaseScore(2, 2, 2, 1, 1, 1, 2, 2, Passed: true), firstWords: 1),
            Result(new CaseScore(1, 2, 1, 0, 1, 0, 2, 1, Passed: false), firstWords: 3),
            Result(new CaseScore(0, 0, 0, 0, 0, 0, 0, 0, Passed: true), firstWords: 2),
        ]);

        Assert.Equal(3, scorecard.Cases);
        Assert.Equal(2, scorecard.Passed);
        Assert.Equal(Scorecard.F1(3, 3, 4), scorecard.ToolF1, precision: 6);
        Assert.Equal(Scorecard.F1(1, 1, 2), scorecard.StepF1, precision: 6);
        Assert.Equal(0.75, scorecard.ArgumentAccuracy, precision: 6);
        Assert.Equal(2, scorecard.FirstWordsMedianSeconds);
        Assert.Equal(3, scorecard.FirstWordsP95Seconds);
    }

    private static CaseResult Result(CaseScore score, double firstWords) =>
        new(new EvaluationCase("x", "y", []), [], score, TimeSpan.FromSeconds(firstWords), TimeSpan.FromSeconds(firstWords + 1), "Hecho.", null);
}
