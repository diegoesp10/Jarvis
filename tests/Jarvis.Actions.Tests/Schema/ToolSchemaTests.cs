using System.Text.Json;
using Jarvis.Actions.Media;
using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Web;
using Jarvis.Core.Tools;
using Microsoft.Extensions.DependencyInjection;

namespace Jarvis.Actions.Tests.Schema;

public sealed class ToolSchemaTests
{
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
    public void Every_registered_tool_has_a_unique_snake_case_name_and_a_description()
    {
        using var services = new ServiceCollection().AddLogging().AddJarvisActions().BuildServiceProvider();

        var tools = services.GetServices<IAssistantTool>().ToList();

        Assert.Equal(12, tools.Count);
        Assert.Equal(tools.Count, tools.Select(tool => tool.Name).Distinct().Count());
        Assert.All(tools, tool =>
        {
            Assert.Matches("^[a-z]+(_[a-z]+)*$", tool.Name);
            Assert.False(string.IsNullOrWhiteSpace(tool.Description));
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
