using Jarvis.Core.Tools;

namespace Jarvis.Core.Conversation;

public interface IConversationEngine
{
    IAsyncEnumerable<string> AskAsync(string userMessage, ToolContext context, CancellationToken ct);

    Task ResetAsync(CancellationToken ct);
}
