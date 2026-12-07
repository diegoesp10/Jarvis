using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Pipeline;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;

namespace Jarvis.Core.Tests.Fakes;

internal static class Frames
{
    public const float Silence = 0f;
    public const float Speech = 1f;
    public const float EndOfSpeech = 2f;
    public const float StrangerSpeech = 3f;
    public const float StrangerEndOfSpeech = 4f;

    public static bool IsStranger(float tag) => tag >= StrangerSpeech;
}

internal abstract record MicrophoneStep;

internal sealed record Sound(float Tag) : MicrophoneStep;

internal sealed record UntilState(AssistantState State) : MicrophoneStep;

internal static class Mic
{
    public static readonly MicrophoneStep Silence = new Sound(Frames.Silence);
    public static readonly MicrophoneStep Speech = new Sound(Frames.Speech);
    public static readonly MicrophoneStep EndOfSpeech = new Sound(Frames.EndOfSpeech);
    public static readonly MicrophoneStep StrangerSpeech = new Sound(Frames.StrangerSpeech);
    public static readonly MicrophoneStep StrangerEndOfSpeech = new Sound(Frames.StrangerEndOfSpeech);

    public static MicrophoneStep Until(AssistantState state) => new UntilState(state);
}

internal sealed class ScriptedMicrophone(AssistantActivity activity, params MicrophoneStep[] steps) : IAudioInput
{
    public Action? Exhausted { get; set; }

    public Action? OnFrame { get; set; }

    public async IAsyncEnumerable<ReadOnlyMemory<float>> CaptureAsync([EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var step in steps)
        {
            switch (step)
            {
                case UntilState until:
                    await activity.WaitForStateAsync(until.State, ct);
                    break;
                case Sound sound:
                    await Task.Yield();
                    OnFrame?.Invoke();
                    yield return new[] { sound.Tag };
                    break;
            }
        }

        Exhausted?.Invoke();
        await Task.Delay(Timeout.Infinite, ct);
    }
}

internal static class ActivityExtensions
{
    public static async Task WaitForStateAsync(this AssistantActivity activity, AssistantState state, CancellationToken ct)
    {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnStateChanged(object? sender, AssistantState changed)
        {
            if (changed == state)
                reached.TrySetResult();
        }

        activity.StateChanged += OnStateChanged;
        try
        {
            if (activity.State != state)
                await reached.Task.WaitAsync(ct);
        }
        finally
        {
            activity.StateChanged -= OnStateChanged;
        }
    }
}

internal sealed class TaggedVoiceActivityDetector : IVoiceActivityDetector
{
    public bool IsSpeechActive { get; private set; }

    public bool TryGetUtterance(ReadOnlySpan<float> samples, [NotNullWhen(true)] out AudioClip? utterance)
    {
        var tag = samples[0];
        IsSpeechActive = tag is Frames.Speech or Frames.StrangerSpeech;
        utterance = tag is Frames.EndOfSpeech or Frames.StrangerEndOfSpeech ? ClipOf(tag) : null;
        return utterance is not null;
    }

    public void Reset() => IsSpeechActive = false;

    private static AudioClip ClipOf(float tag)
    {
        var samples = new float[AudioFormat.InputSampleRate];
        Array.Fill(samples, tag);
        return new AudioClip(samples, AudioFormat.InputSampleRate);
    }
}

internal sealed class TaggedSpeakers(bool enrolled) : ISpeakerVerifier
{
    public bool IsAvailable => true;

    public bool IsEnrolled { get; private set; } = enrolled;

    public SpeakerMatch Identify(AudioClip speech)
    {
        if (!IsEnrolled || speech.Samples.IsEmpty)
            return SpeakerMatch.Unknown;

        return Frames.IsStranger(speech.Samples.Span[0]) ? SpeakerMatch.Stranger : SpeakerMatch.Owner;
    }

    public Task<EnrollmentResult> EnrollAsync(IReadOnlyList<AudioClip> samples, EnrollmentMode mode, CancellationToken ct)
    {
        IsEnrolled = true;
        return Task.FromResult(new EnrollmentResult(samples.Count, 0, samples.Count));
    }
}

internal sealed class RecordingDucker : IAudioDucker
{
    public int Ducks { get; private set; }

    public bool IsDucked { get; private set; }

    public IDisposable Duck()
    {
        Ducks++;
        IsDucked = true;
        return new Restore(this);
    }

    private sealed class Restore(RecordingDucker ducker) : IDisposable
    {
        public void Dispose() => ducker.IsDucked = false;
    }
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

    public int Resets { get; private set; }

    public Task ResetAsync(CancellationToken ct)
    {
        Resets++;
        return Task.CompletedTask;
    }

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

internal sealed class RecordingSpeaker(int holdFirst = 0) : IAudioOutput
{
    public int Played { get; private set; }

    public int Interrupted { get; private set; }

    public async Task PlayAsync(AudioClip clip, CancellationToken ct)
    {
        if (++Played > holdFirst)
            return;

        try
        {
            await Task.Delay(Timeout.Infinite, ct);
        }
        catch (OperationCanceledException)
        {
            Interrupted++;
            throw;
        }
    }
}

internal sealed class ConfirmingConversation(string question) : IConversationEngine
{
    public Task ResetAsync(CancellationToken ct) => Task.CompletedTask;

    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var confirmed = await context.Confirmation.ConfirmAsync(question, ct);
        yield return confirmed ? "Apagando." : "De acuerdo, no lo apago.";
    }
}

internal sealed class RecordingVoiceConversation(string prompt) : IConversationEngine
{
    public Task ResetAsync(CancellationToken ct) => Task.CompletedTask;

    public AudioClip? Recorded { get; private set; }

    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        Recorded = await context.Voice.RecordAsync(prompt, ct);
        yield return Recorded is null ? "No te he oído." : "Grabado.";
    }
}

internal sealed class FailingConversation(Exception failure) : IConversationEngine
{
    public Task ResetAsync(CancellationToken ct) => Task.CompletedTask;

    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        await Task.FromException(failure);
        yield break;
    }
}

internal sealed class StubConfirmation(bool answer) : IUserConfirmation
{
    public Task<bool> ConfirmAsync(string question, CancellationToken ct) => Task.FromResult(answer);
}

internal sealed class SilentVoice : IVoiceRecorder
{
    public Task<AudioClip?> RecordAsync(string prompt, CancellationToken ct) => Task.FromResult<AudioClip?>(null);
}

internal sealed class ErrorCollectingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
{
    public List<string> Errors { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

    public void Log<TState>(
        Microsoft.Extensions.Logging.LogLevel logLevel,
        Microsoft.Extensions.Logging.EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel >= Microsoft.Extensions.Logging.LogLevel.Warning)
            Errors.Add($"{formatter(state, exception)} {exception}");
    }
}
