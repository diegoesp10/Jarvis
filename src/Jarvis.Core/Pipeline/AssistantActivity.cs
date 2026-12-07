using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;

namespace Jarvis.Core.Pipeline;

public sealed class AssistantActivity
{
    private int state;
    private int tone;

    public event EventHandler<AssistantState>? StateChanged;

    public event EventHandler<ConversationTone>? ToneChanged;

    public event EventHandler<TranscriptLine>? TranscriptAdded;

    public event EventHandler<AudioLevel>? LevelChanged;

    public event EventHandler<string>? ProblemReported;

    public AssistantState State => (AssistantState)Volatile.Read(ref state);

    public ConversationTone Tone => (ConversationTone)Volatile.Read(ref tone);

    public void ReportState(AssistantState newState)
    {
        if ((AssistantState)Interlocked.Exchange(ref state, (int)newState) != newState)
            StateChanged?.Invoke(this, newState);
    }

    public void ReportTone(ConversationTone newTone)
    {
        if ((ConversationTone)Interlocked.Exchange(ref tone, (int)newTone) != newTone)
            ToneChanged?.Invoke(this, newTone);
    }

    public void ReportTranscript(Speaker speaker, string text) =>
        TranscriptAdded?.Invoke(this, new TranscriptLine(speaker, text));

    public void ReportProblem(string message) => ProblemReported?.Invoke(this, message);

    public void ReportLevel(AudioDirection direction, ReadOnlySpan<float> samples)
    {
        if (LevelChanged is { } handler)
            handler(this, AudioLevel.Measure(direction, samples));
    }

    public void ReportSilence(AudioDirection direction) => LevelChanged?.Invoke(this, AudioLevel.Silence(direction));
}
