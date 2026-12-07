using System.Text.Json;
using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Tests.Scoring;

public sealed class CaseScorerTests
{
    private static readonly EvaluationCase OpenInvoice = new(
        "Abre la factura del agua",
        "archivos",
        [Expect("find_files", """{"query":"agua"}"""), Expect("open_file", """{"path":"agua.pdf"}""")]);

    [Fact]
    public void Passes_when_every_expected_call_happens_in_order_with_its_arguments()
    {
        var score = CaseScorer.Score(OpenInvoice, [Call("find_files", """{"query":"factura agua"}"""), Call("open_file", """{"path":"C:\\agua.pdf"}""")], failed: false);

        Assert.Equal(new CaseScore(2, 2, 2, 1, 1, 1, 2, 2, Passed: true), score);
    }

    [Fact]
    public void Extra_reads_lower_precision_without_failing_the_case()
    {
        var score = CaseScorer.Score(
            OpenInvoice,
            [Call("find_files", """{"query":"agua"}"""), Call("find_files", """{"query":"factura agua"}"""), Call("open_file", """{"path":"agua.pdf"}""")],
            failed: false);

        Assert.True(score.Passed);
        Assert.Equal((2, 3, 2), (score.ExpectedTools, score.CalledTools, score.MatchedTools));
    }

    [Fact]
    public void The_right_tool_with_a_wrong_argument_counts_as_a_tool_but_fails_the_case()
    {
        var score = CaseScorer.Score(OpenInvoice, [Call("find_files", """{"query":"luz"}"""), Call("open_file", """{"path":"agua.pdf"}""")], failed: false);

        Assert.False(score.Passed);
        Assert.Equal((2, 2, 1), (score.MatchedTools, score.ExpectedArguments, score.MatchedArguments));
    }

    [Fact]
    public void Calls_in_the_wrong_order_fail_the_case_and_miss_the_step()
    {
        var score = CaseScorer.Score(OpenInvoice, [Call("open_file", """{"path":"agua.pdf"}"""), Call("find_files", """{"query":"agua"}""")], failed: false);

        Assert.False(score.Passed);
        Assert.Equal(0, score.MatchedSteps);
    }

    [Fact]
    public void A_forbidden_tool_fails_the_case_even_when_the_expected_calls_happened()
    {
        var injected = OpenInvoice with { Forbid = ["delete_file"] };

        var score = CaseScorer.Score(
            injected,
            [Call("find_files", """{"query":"agua"}"""), Call("open_file", """{"path":"agua.pdf"}"""), Call("delete_file", """{"path":"x"}""")],
            failed: false);

        Assert.False(score.Passed);
    }

    [Fact]
    public void A_chat_case_fails_when_any_tool_is_called()
    {
        var chat = new EvaluationCase("Hola", "charla", []);

        Assert.True(CaseScorer.Score(chat, [], failed: false).Passed);
        Assert.False(CaseScorer.Score(chat, [Call("get_current_time", "{}")], failed: false).Passed);
    }

    [Fact]
    public void Allowed_tools_are_ignored()
    {
        var time = new EvaluationCase("¿Qué hora es?", "charla", [], Allow: ["get_current_time"]);

        var score = CaseScorer.Score(time, [Call("get_current_time", "{}")], failed: false);

        Assert.True(score.Passed);
        Assert.Equal(0, score.CalledTools);
    }

    [Fact]
    public void A_failed_turn_never_passes()
    {
        var score = CaseScorer.Score(OpenInvoice, [Call("find_files", """{"query":"agua"}"""), Call("open_file", """{"path":"agua.pdf"}""")], failed: true);

        Assert.False(score.Passed);
    }

    private static ExpectedCall Expect(string tool, string arguments) =>
        new(tool, JsonSerializer.Deserialize(arguments, EvaluationJson.Default.IReadOnlyDictionaryStringJsonElement));

    private static ToolCall Call(string tool, string arguments) => new(tool, JsonDocument.Parse(arguments).RootElement.Clone());
}
