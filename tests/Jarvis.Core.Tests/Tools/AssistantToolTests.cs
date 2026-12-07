using System.ComponentModel;
using System.Text.Json;
using Jarvis.Core.Tests.Fakes;
using Jarvis.Core.Tools;

namespace Jarvis.Core.Tests.Tools;

public sealed class AssistantToolTests
{
    [Fact]
    public void Schema_is_generated_from_the_arguments_record()
    {
        var schema = new SetVolumeTool().ParametersSchema;

        Assert.Equal("object", schema.GetProperty("type").GetString());
        var level = schema.GetProperty("properties").GetProperty("level");
        Assert.Equal("integer", level.GetProperty("type").GetString());
        Assert.Equal("Volume from 0 to 100.", level.GetProperty("description").GetString());
        Assert.Contains("level", schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Arguments_from_the_llm_are_deserialized()
    {
        using var arguments = JsonDocument.Parse("""{ "level": 40 }""");

        var result = await new SetVolumeTool().InvokeAsync(
            arguments.RootElement,
            new ToolContext(new StubConfirmation(true), new SilentVoice()),
            TestContext.Current.CancellationToken);

        Assert.Equal("Volume set to 40.", result);
    }

    private sealed record SetVolumeArgs([property: Description("Volume from 0 to 100.")] int Level);

    private sealed class SetVolumeTool : AssistantTool<SetVolumeArgs>
    {
        public override string Name => "set_volume";

        public override string Description => "Sets the master volume.";

        protected override Task<string> ExecuteAsync(SetVolumeArgs args, ToolContext context, CancellationToken ct) =>
            Task.FromResult($"Volume set to {args.Level}.");
    }
}
