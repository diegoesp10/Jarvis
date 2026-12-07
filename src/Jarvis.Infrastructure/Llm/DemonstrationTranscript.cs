using System.Globalization;
using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal static class DemonstrationTranscript
{
    private const string NoResult = "Done.";

    public static IReadOnlyList<Message> Create(IEnumerable<Demonstration> demonstrations, IReadOnlySet<string> tools)
    {
        List<Message> transcript = [];
        foreach (var demonstration in demonstrations)
        {
            Validate(demonstration, tools);
            transcript.Add(new Message(ChatRole.User, demonstration.Request));
            if (demonstration.Tool is { } tool)
            {
                transcript.Add(new Message(ChatRole.Assistant, string.Empty)
                {
                    ToolCalls = [new Message.ToolCall { Function = new Message.Function { Name = tool, Arguments = Typed(demonstration.Arguments) } }],
                });
                transcript.Add(new Message(ChatRole.Tool, demonstration.Result ?? NoResult) { ToolName = tool });
            }

            transcript.Add(new Message(ChatRole.Assistant, demonstration.Reply));
        }

        return transcript;
    }

    private static void Validate(Demonstration demonstration, IReadOnlySet<string> tools)
    {
        if (string.IsNullOrWhiteSpace(demonstration.Request) || string.IsNullOrWhiteSpace(demonstration.Reply))
            throw new InvalidOperationException("Every Jarvis:Ollama:Demonstrations entry needs a Request and a Reply.");

        if (demonstration.Tool is { } tool && !tools.Contains(tool))
            throw new InvalidOperationException($"The demonstration \"{demonstration.Request}\" calls {tool}, which is not a Jarvis tool.");
    }

    private static Dictionary<string, object?> Typed(Dictionary<string, string> arguments) =>
        arguments.ToDictionary(argument => argument.Key, argument => Typed(argument.Value), StringComparer.Ordinal);

    private static object? Typed(string value)
    {
        if (bool.TryParse(value, out var flag))
            return flag;

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            return number;

        return value;
    }
}
