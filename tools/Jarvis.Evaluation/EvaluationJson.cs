using System.Text.Json;
using System.Text.Json.Serialization;
using Jarvis.Evaluation.Cases;
using Jarvis.Evaluation.Reporting;

namespace Jarvis.Evaluation;

[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    WriteIndented = true,
    AllowTrailingCommas = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CaseFile))]
[JsonSerializable(typeof(ReportFile))]
[JsonSerializable(typeof(JsonElement))]
internal sealed partial class EvaluationJson : JsonSerializerContext;
