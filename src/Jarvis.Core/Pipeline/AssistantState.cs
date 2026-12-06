namespace Jarvis.Core.Pipeline;

public enum AssistantState
{
    Idle,
    WaitingForWakeWord,
    Listening,
    Thinking,
    Speaking,
}
