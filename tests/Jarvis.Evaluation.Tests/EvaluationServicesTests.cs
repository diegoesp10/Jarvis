using System.Text.Json;
using Jarvis.Actions;
using Jarvis.Core.Tools;
using Jarvis.Core.Vision;
using Jarvis.Evaluation.Running;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Jarvis.Evaluation.Tests;

public sealed class EvaluationServicesTests
{
    [Fact]
    public async Task Every_tool_only_records_its_call_and_never_acts()
    {
        using var services = CatalogServices.Build();
        var recorder = services.GetRequiredService<CallRecorder>();
        recorder.Begin(new Dictionary<string, string> { ["power"] = "Shutting down in 10 seconds." });
        var tools = services.GetServices<IAssistantTool>().ToList();
        var power = Assert.Single(tools, tool => tool.Name == "power");

        var result = await power.InvokeAsync(
            JsonDocument.Parse("""{"action":"shutdown"}""").RootElement,
            Unattended.Context,
            TestContext.Current.CancellationToken);

        Assert.All(tools, tool => Assert.IsType<RecordingTool>(tool));
        Assert.Equal("Shutting down in 10 seconds.", result);
        var call = Assert.Single(recorder.Calls);
        Assert.Equal("power", call.Tool);
        Assert.Equal("shutdown", call.Arguments.GetProperty("action").GetString());
    }
}

internal static class CatalogServices
{
    public static ServiceProvider Build() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<IVisionModel, NoVision>()
            .AddJarvisActions()
            .AddJarvisEvaluation()
            .BuildServiceProvider();

    private sealed class NoVision : IVisionModel
    {
        public Task<string> DescribeAsync(ReadOnlyMemory<byte> image, ImageKind kind, string question, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
