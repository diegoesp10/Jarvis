using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Jarvis.Core.Tools;

public static class ToolJson
{
    public static JsonSerializerOptions SerializerOptions { get; } = CreateSerializerOptions();

    private static readonly JsonSchemaExporterOptions SchemaOptions = new()
    {
        TreatNullObliviousAsNonNullable = true,
        TransformSchemaNode = AddDescription,
    };

    public static JsonElement CreateSchema(Type argumentsType)
    {
        var schema = SerializerOptions.GetJsonSchemaAsNode(argumentsType, SchemaOptions);
        return JsonSerializer.SerializeToElement(schema, SerializerOptions);
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
        };
        options.MakeReadOnly();
        return options;
    }

    private static JsonNode AddDescription(JsonSchemaExporterContext context, JsonNode schema)
    {
        var description = context.PropertyInfo is { } property
            ? GetDescription(property.AttributeProvider) ?? GetDescription(property.AssociatedParameter?.AttributeProvider)
            : GetDescription(context.TypeInfo.Type);

        if (description is not null && schema is JsonObject node && !node.ContainsKey("description"))
            node.Insert(0, "description", description);

        return schema;
    }

    private static string? GetDescription(ICustomAttributeProvider? provider) =>
        provider?.GetCustomAttributes(typeof(DescriptionAttribute), inherit: true)
            .OfType<DescriptionAttribute>()
            .FirstOrDefault()?.Description;
}
