using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;

namespace Jarvis.Core.Tests.Fakes;

internal static class Frames
{
    public const float Silence = 0f;
    public const float EndOfSpeech = 1f;

    public static ReadOnlyMemory<float> Of(float tag) => new[] { tag };
}

internal sealed class ScriptedMicrophone(params ReadOnlyMemory<float>[][] sessions) : IAudioInput
{
    private int session;

    public Action? Exhausted { get; set; }

    public Action? OnFrame { get; set; }

    public async IAsyncEnumerable<ReadOnlyMemory<float>> CaptureAsync([EnumeratorCancellation] CancellationToken ct)
    {
        if (session == sessions.Length)
        {
            Exhausted?.Invoke();
            await Task.Delay(Timeout.Infinite, ct);
        }

        foreach (var frame in sessions[session++])
        {
            await Task.Yield();
            OnFrame?.Invoke();
            yield return frame;
        }
    }
}

internal sealed class TaggedVoiceActivityDetector : IVoiceActivityDetector
{
    public bool IsSpeechActive => false;

    public bool TryGetUtterance(ReadOnlySpan<float> samples, [NotNullWhen(true)] out AudioClip? utterance)
    {
        utterance = samples[0] == Frames.EndOfSpeech ? new AudioClip(new float[16_000], AudioFormat.InputSampleRate) : null;
        return utterance is not null;
    }

    public void Reset() { }
}

internal sealed class ScriptedSpeechToText(params string[] transcripts) : ISpeechToText
{
    private readonly Queue<string> transcripts = new(transcripts);

    public int Calls { get; private set; }

    public Task<string> TranscribeAsync(AudioClip audio, CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(transcripts.Dequeue());
    }
}

internal sealed class ScriptedConversation(params string[] deltas) : IConversationEngine
{
    public List<string> Questions { get; } = [];

    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        Questions.Add(userMessage);
        foreach (var delta in deltas)
        {
            await Task.Yield();
            yield return delta;
        }
    }
}

internal sealed class RecordingTextToSpeech : ITextToSpeech
{
    public List<string> Texts { get; } = [];

    public Task<AudioClip> SynthesizeAsync(string text, CancellationToken ct)
    {
        Texts.Add(text);
        return Task.FromResult(new AudioClip(new float[text.Length], 22_050));
    }
}

internal sealed class RecordingSpeaker : IAudioOutput
{
    public int Played { get; private set; }

    public Task PlayAsync(AudioClip clip, CancellationToken ct)
    {
        Played++;
        return Task.CompletedTask;
    }
}

internal sealed class ConfirmingConversation(string question) : IConversationEngine
{
    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var confirmed = await context.Confirmation.ConfirmAsync(question, ct);
        yield return confirmed ? "Apagando." : "De acuerdo, no lo apago.";
    }
}

internal sealed class StubConfirmation(bool answer) : IUserConfirmation
{
    public Task<bool> ConfirmAsync(string question, CancellationToken ct) => Task.FromResult(answer);
}
