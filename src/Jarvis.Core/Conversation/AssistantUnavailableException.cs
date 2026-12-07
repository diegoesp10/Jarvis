namespace Jarvis.Core.Conversation;

public sealed class AssistantUnavailableException(string spokenReason, Exception innerException)
    : Exception(spokenReason, innerException)
{
    public string SpokenReason => Message;
}
