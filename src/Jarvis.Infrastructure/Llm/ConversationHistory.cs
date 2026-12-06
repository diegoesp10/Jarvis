using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal sealed class ConversationHistory(string systemPrompt, int maxTurns)
{
    private readonly Message system = new(ChatRole.System, systemPrompt);
    private readonly Queue<IReadOnlyList<Message>> turns = new();

    public IEnumerable<Message> Messages => turns.SelectMany(turn => turn).Prepend(system);

    public void Commit(IReadOnlyList<Message> turn)
    {
        turns.Enqueue(turn);
        while (turns.Count > maxTurns)
            turns.Dequeue();
    }
}
