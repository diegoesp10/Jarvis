using System.Text.Json;

namespace Jarvis.Evaluation.Cases;

internal sealed record ExpectedCall(string Tool, IReadOnlyDictionary<string, JsonElement>? Arguments = null);
