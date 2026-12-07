using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal sealed class ConversationHistory(string systemPrompt, IReadOnlyList<Message> demonstrations, int maxTurns)
{
    private const int MaxRememberedToolResult = 600;

    private readonly Message[] preamble = [new(ChatRole.System, systemPrompt), .. demonstrations];
    private readonly Queue<IReadOnlyList<Message>> turns = new();

    public IEnumerable<Message> Messages => preamble.Concat(turns.SelectMany(turn => turn));

    public void Commit(IReadOnlyList<Message> turn)
    {
        turns.Enqueue([.. turn.Select(Remembered)]);
        while (turns.Count > maxTurns)
            turns.Dequeue();
    }

    public void Clear() => turns.Clear();

    private static Message Remembered(Message message) =>
        message.Role == ChatRole.Tool && message.Content is { Length: > MaxRememberedToolResult } content
            ? new Message(ChatRole.Tool, string.Concat(content.AsSpan(0, MaxRememberedToolResult), "…")) { ToolName = message.ToolName }
            : message;
}
