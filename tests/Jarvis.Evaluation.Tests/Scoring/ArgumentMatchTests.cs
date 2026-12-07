using System.Text.Json;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Tests.Scoring;

public sealed class ArgumentMatchTests
{
    [Theory]
    [InlineData("\"factura luz\"", """{"query":"la factura de la luz"}""")]
    [InlineData("\"notas reunion.txt\"", """{"query":"C:\\Users\\Diego\\Notas reunión.txt"}""")]
    [InlineData("\"bloc|notepad\"", """{"query":"Notepad"}""")]
    [InlineData("30", """{"query":30}""")]
    [InlineData("30", """{"query":"30"}""")]
    [InlineData("true", """{"query":true}""")]
    [InlineData("false", """{"Query":"false"}""")]
    public void Accepts_what_means_the_same(string expected, string arguments) =>
        Assert.True(ArgumentMatch.Matches("query", Json(expected), Json(arguments)));

    [Theory]
    [InlineData("\"memory\"", """{"query":"summary"}""")]
    [InlineData("\"factura luz\"", """{"query":"factura del agua"}""")]
    [InlineData("30", """{"query":40}""")]
    [InlineData("true", """{"query":false}""")]
    [InlineData("\"queen\"", """{"other":"queen"}""")]
    [InlineData("\"queen\"", """{"query":null}""")]
    public void Rejects_what_differs_or_is_missing(string expected, string arguments) =>
        Assert.False(ArgumentMatch.Matches("query", Json(expected), Json(arguments)));

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement.Clone();
}
