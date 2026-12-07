using System.Text.Json;
using Jarvis.Evaluation.Scoring;

namespace Jarvis.Evaluation.Running;

internal sealed class CallRecorder
{
    private const string NoCannedResult = "Done.";

    private readonly List<ToolCall> calls = [];
    private IReadOnlyDictionary<string, string> results = new Dictionary<string, string>();

    public IReadOnlyList<ToolCall> Calls => calls;

    public void Begin(IReadOnlyDictionary<string, string> cannedResults)
    {
        calls.Clear();
        results = cannedResults;
    }

    public string Record(string tool, JsonElement arguments)
    {
        calls.Add(new ToolCall(tool, arguments.Clone()));
        return results.GetValueOrDefault(tool, NoCannedResult);
    }
}
