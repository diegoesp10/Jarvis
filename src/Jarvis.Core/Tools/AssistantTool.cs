using System.Text.Json;

namespace Jarvis.Core.Tools;

public abstract class AssistantTool<TArgs> : IAssistantTool
{
    private static readonly JsonElement Schema = ToolJson.CreateSchema(typeof(TArgs));

    public abstract string Name { get; }

    public abstract string Description { get; }

    public JsonElement ParametersSchema => Schema;

    public Task<string> InvokeAsync(JsonElement arguments, ToolContext context, CancellationToken ct)
    {
        var args = arguments.Deserialize<TArgs>(ToolJson.SerializerOptions)
            ?? throw new ArgumentException($"Tool '{Name}' received null arguments.", nameof(arguments));
        return ExecuteAsync(args, context, ct);
    }

    protected abstract Task<string> ExecuteAsync(TArgs args, ToolContext context, CancellationToken ct);
}
