namespace Jarvis.Core.Conversation;

public enum Speaker
{
    User,
    Assistant,
}

public sealed record TranscriptLine(Speaker Speaker, string Text);
