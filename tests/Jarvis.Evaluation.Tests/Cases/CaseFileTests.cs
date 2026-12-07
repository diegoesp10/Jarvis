using System.Text.Json;
using Jarvis.Core.Tools;
using Jarvis.Evaluation.Cases;
using Microsoft.Extensions.DependencyInjection;

namespace Jarvis.Evaluation.Tests.Cases;

public sealed class CaseFileTests
{
    private const char AlternativeSeparator = '|';

    [Fact]
    public async Task The_shipped_cases_only_use_tools_and_arguments_that_exist()
    {
        var file = await CaseFile.LoadAsync(CaseFile.Locate("cases.json"), TestContext.Current.CancellationToken);
        using var services = CatalogServices.Build();
        var schemas = services.GetServices<IAssistantTool>().ToDictionary(tool => tool.Name, tool => tool.ParametersSchema, StringComparer.Ordinal);

        Assert.NotEmpty(file.Cases);
        Assert.All(file.Defaults.Keys, tool => Assert.Contains(tool, schemas.Keys));
        Assert.All(file.Cases, evaluationCase =>
        {
            var named = (evaluationCase.Forbid ?? []).Concat(evaluationCase.Allow ?? []).Concat(evaluationCase.Results?.Keys ?? []);
            Assert.All(named, tool => Assert.Contains(tool, schemas.Keys));
            Assert.All(evaluationCase.Expect, call =>
            {
                Assert.True(schemas.TryGetValue(call.Tool, out var schema), $"{evaluationCase.Request}: there is no tool {call.Tool}");
                foreach (var (name, value) in call.Arguments ?? new Dictionary<string, JsonElement>())
                    AssertAccepted(evaluationCase.Request, schema, name, value);
            });
        });
    }

    [Fact]
    public async Task Every_tool_is_exercised_by_at_least_one_case()
    {
        var file = await CaseFile.LoadAsync(CaseFile.Locate("cases.json"), TestContext.Current.CancellationToken);
        using var services = CatalogServices.Build();

        var exercised = file.Cases
            .SelectMany(evaluationCase => evaluationCase.Expect.Select(call => call.Tool).Concat(evaluationCase.Allow ?? []))
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(services.GetServices<IAssistantTool>(), tool => Assert.Contains(tool.Name, exercised));
    }

    private static void AssertAccepted(string request, JsonElement schema, string name, JsonElement value)
    {
        Assert.True(
            schema.GetProperty("properties").TryGetProperty(name, out var property),
            $"{request}: the tool has no argument {name}");

        if (!property.TryGetProperty("enum", out var options) || value.ValueKind != JsonValueKind.String)
            return;

        var allowed = options.EnumerateArray().Select(option => option.GetString()).ToList();
        foreach (var option in (value.GetString() ?? string.Empty).Split(AlternativeSeparator))
            Assert.True(allowed.Contains(option), $"{request}: {option} is not one of {string.Join(", ", allowed)}");
    }
}
