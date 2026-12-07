using System.Text.Encodings.Web;
using System.Text.Json;

namespace Jarvis.Evaluation.Reporting;

internal static class CompactJson
{
    private static readonly JsonSerializerOptions Options = new(EvaluationJson.Default.Options)
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string Of(JsonElement value) => JsonSerializer.Serialize(value, Options);

    public static string Of(IReadOnlyDictionary<string, JsonElement> value) => JsonSerializer.Serialize(value, Options);
}
