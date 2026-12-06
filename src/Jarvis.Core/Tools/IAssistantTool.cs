using System.Text.Json;

namespace Jarvis.Core.Tools;

public interface IAssistantTool
{
    string Name { get; }

    string Description { get; }

    JsonElement ParametersSchema { get; }

    Task<string> InvokeAsync(JsonElement arguments, ToolContext context, CancellationToken ct);
}
