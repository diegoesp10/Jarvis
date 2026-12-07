using System.Text.Json;

namespace Jarvis.Evaluation.Scoring;

internal sealed record ToolCall(string Tool, JsonElement Arguments);
