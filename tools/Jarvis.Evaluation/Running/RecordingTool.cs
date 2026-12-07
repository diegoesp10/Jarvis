using System.Text.Json;
using Jarvis.Core.Tools;

namespace Jarvis.Evaluation.Running;

internal sealed class RecordingTool(IAssistantTool tool, CallRecorder recorder) : IAssistantTool
{
    public string Name => tool.Name;

    public string Description => tool.Description;

    public JsonElement ParametersSchema => tool.ParametersSchema;

    public Task<string> InvokeAsync(JsonElement arguments, ToolContext context, CancellationToken ct) =>
        Task.FromResult(recorder.Record(Name, arguments));
}
