using System.Text.Json;
using Jarvis.Actions.Desktop;
using Jarvis.Actions.Media;
using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Web;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;
using Jarvis.Core.Vision;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Jarvis.Actions.Tests.Schema;

public sealed class ToolSchemaTests
{
    private const int MaxDescriptionLength = 260;

    [Fact]
    public void Enum_arguments_are_offered_as_snake_case_strings()
    {
        var schema = new ControlMediaTool(new NoMediaKeys()).ParametersSchema;

        var values = schema.GetProperty("properties").GetProperty("action").GetProperty("enum")
            .EnumerateArray().Select(value => value.GetString());

        Assert.Equal(["play_pause", "next", "previous", "stop"], values);
    }

    [Fact]
    public void Optional_arguments_are_not_required()
    {
        var schema = new SearchWebTool(new RecordingShell()).ParametersSchema;

        var required = schema.GetProperty("required").EnumerateArray().Select(value => value.GetString());

        Assert.Equal(["query"], required);
    }

    [Fact]
    public void Every_registered_tool_has_a_unique_snake_case_name_and_a_concise_description()
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<ISpeakerVerifier>(new RecordingSpeakers())
            .AddSingleton<IVisionModel>(new FakeVision("nothing"))
            .AddSingleton(Options.Create(new DesktopOptions()))
            .AddJarvisActions()
            .BuildServiceProvider();

        var tools = services.GetServices<IAssistantTool>().ToList();

        Assert.Equal(29, tools.Count);
        Assert.Equal(tools.Count, tools.Select(tool => tool.Name).Distinct().Count());
        Assert.All(tools, tool =>
        {
            Assert.Matches("^[a-z]+(_[a-z]+)*$", tool.Name);
            Assert.InRange(tool.Description.Trim().Length, 1, MaxDescriptionLength);
            Assert.Equal(JsonValueKind.Object, tool.ParametersSchema.ValueKind);
        });
    }

    private sealed class NoMediaKeys : IMediaKeys
    {
        public void Press(MediaAction action)
        {
        }
    }
}
