using System.Text.Json;
using Jarvis.Core.Tools;
using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal static class OllamaToolDefinitions
{
    public static Tool Create(IAssistantTool tool) => new()
    {
        Function = new Function
        {
            Name = tool.Name,
            Description = tool.Description,
            Parameters = CreateParameters(tool.ParametersSchema),
        },
    };

    private static Parameters CreateParameters(JsonElement schema)
    {
        var properties = new Dictionary<string, Property>(StringComparer.Ordinal);
        if (schema.TryGetProperty("properties", out var schemaProperties))
        {
            foreach (var property in schemaProperties.EnumerateObject())
                properties[property.Name] = CreateProperty(property.Value);
        }

        return new Parameters
        {
            Properties = properties,
            Required = schema.TryGetProperty("required", out var required)
                ? [.. required.EnumerateArray().Select(name => name.GetString()!)]
                : [],
        };
    }

    private static Property CreateProperty(JsonElement schema) => new()
    {
        Type = GetType(schema),
        Description = schema.TryGetProperty("description", out var description) ? description.GetString() : null,
        Enum = schema.TryGetProperty("enum", out var values)
            ? [.. values.EnumerateArray().Where(value => value.ValueKind != JsonValueKind.Null).Select(ToText)]
            : null,
    };

    private static string? GetType(JsonElement schema)
    {
        if (!schema.TryGetProperty("type", out var type))
            return schema.TryGetProperty("enum", out _) ? "string" : null;

        return type.ValueKind == JsonValueKind.Array
            ? type.EnumerateArray().Select(item => item.GetString()).FirstOrDefault(name => name != "null")
            : type.GetString();
    }

    private static string ToText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
}
