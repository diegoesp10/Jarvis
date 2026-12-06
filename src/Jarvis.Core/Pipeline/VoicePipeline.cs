using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Jarvis.Core.Pipeline;

public sealed partial class VoicePipeline(
    IAudioInput microphone,
    IVoiceActivityDetector voiceActivity,
    ISpeechToText speechToText,
    IConversationEngine conversation,
    ITextToSpeech textToSpeech,
    IAudioOutput speaker,
    AssistantActivity activity,
    IOptions<PipelineOptions> options,
    TimeProvider timeProvider,
    ILogger<VoicePipeline> logger) : IVoicePipeline
{
    private readonly PipelineOptions settings = options.Value;
    private readonly WakeWordMatcher wakeWord = new(options.Value.WakeWords);
    private AudioClip? acknowledgement;

    public async Task RunAsync(CancellationToken ct)
    {
        var tools = new ToolContext(new VoiceConfirmation(this));
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    var request = await WaitForRequestAsync(ct);
                    while (request is not null)
                    {
                        await RespondAsync(request, tools, ct);
                        request = await ListenForFollowUpAsync(ct);
                    }
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    LogTurnFailed(ex);
                    await Task.Delay(settings.ErrorBackoff, timeProvider, ct);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        finally
        {
            activity.ReportState(AssistantState.Idle);
        }
    }

    private async Task<string?> WaitForRequestAsync(CancellationToken ct)
    {
        var request = await WaitForWakeWordAsync(ct);
        if (request is not { Length: 0 })
            return request;

        await AcknowledgeAsync(ct);
        var text = await ListenAsync(settings.ListenTimeout, ct);
        return text is null ? null : WithoutWakeWord(text);
    }

    private async Task<string?> WaitForWakeWordAsync(CancellationToken ct)
    {
        activity.ReportState(AssistantState.WaitingForWakeWord);
        activity.ReportTone(ConversationTone.Neutral);
        voiceActivity.Reset();

        await foreach (var frame in microphone.CaptureAsync(ct).WithCancellation(ct))
        {
            if (!voiceActivity.TryGetUtterance(frame.Span, out var utterance))
                continue;

            var heard = await speechToText.TranscribeAsync(utterance, ct);
            if (heard.Length == 0)
                continue;

            LogHeard(heard);
            if (wakeWord.TryMatch(heard, out var request))
            {
                LogWakeWordDetected(request);
                return request;
            }
        }

        return null;
    }

    private async Task<string?> ListenForFollowUpAsync(CancellationToken ct)
    {
        if (settings.FollowUpWindow <= TimeSpan.Zero)
            return null;

        var text = await ListenAsync(settings.FollowUpWindow, ct);
        return text is null ? null : WithoutWakeWord(text);
    }

    private async Task<string?> ListenAsync(TimeSpan timeout, CancellationToken ct)
    {
        activity.ReportState(AssistantState.Listening);
        voiceActivity.Reset();

        var listeningSince = timeProvider.GetTimestamp();
        await foreach (var frame in microphone.CaptureAsync(ct).WithCancellation(ct))
        {
            if (voiceActivity.TryGetUtterance(frame.Span, out var utterance))
            {
                activity.ReportState(AssistantState.Thinking);
                var text = await speechToText.TranscribeAsync(utterance, ct);
                if (text.Length > 0)
                    return text;

                LogNothingUnderstood();
                activity.ReportState(AssistantState.Listening);
            }
            else if (!voiceActivity.IsSpeechActive && timeProvider.GetElapsedTime(listeningSince) > timeout)
            {
                LogListenTimedOut(timeout);
                return null;
            }
        }

        return null;
    }

    private string WithoutWakeWord(string text) =>
        wakeWord.TryMatch(text, out var request) && request.Length > 0 ? request : text;

    private async Task AcknowledgeAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.WakeAcknowledgement))
            return;

        acknowledgement ??= await textToSpeech.SynthesizeAsync(settings.WakeAcknowledgement, ct);
        activity.ReportState(AssistantState.Speaking);
        await speaker.PlayAsync(acknowledgement, ct);
    }

    private async Task RespondAsync(string request, ToolContext tools, CancellationToken ct)
    {
        activity.ReportState(AssistantState.Thinking);
        activity.ReportTone(ConversationTone.Neutral);
        activity.ReportTranscript(Speaker.User, request);
        LogUserSaid(request);

        await foreach (var sentence in SentenceChunker.ChunkAsync(conversation.AskAsync(request, tools, ct), ct))
        {
            if (ToneMarker.Find(sentence) is { } tone)
                activity.ReportTone(tone);

            await SpeakAsync(sentence, ct);
        }
    }

    private async Task SpeakAsync(string text, CancellationToken ct)
    {
        var spoken = SpokenText.Clean(text);
        if (spoken.Length == 0)
            return;

        activity.ReportTranscript(Speaker.Assistant, spoken);
        LogAssistantSaid(spoken);

        var audio = await textToSpeech.SynthesizeAsync(spoken, ct);
        activity.ReportState(AssistantState.Speaking);
        await speaker.PlayAsync(audio, ct);
    }

    private async Task<bool> ConfirmAsync(string question, CancellationToken ct)
    {
        activity.ReportTone(ConversationTone.Alert);
        await SpeakAsync(question, ct);
        var answer = await ListenAsync(settings.ListenTimeout, ct);
        if (answer is not null)
            activity.ReportTranscript(Speaker.User, answer);

        var confirmed = answer is not null && Affirmation.IsYes(answer);
        LogConfirmation(question, answer ?? string.Empty, confirmed);
        activity.ReportState(AssistantState.Thinking);
        return confirmed;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Heard: {Text}")]
    private partial void LogHeard(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Wake word detected (request: \"{Request}\")")]
    private partial void LogWakeWordDetected(string request);

    [LoggerMessage(Level = LogLevel.Information, Message = "Nothing said within {Timeout}; back to sleep")]
    private partial void LogListenTimedOut(TimeSpan timeout);

    [LoggerMessage(Level = LogLevel.Information, Message = "User asked: {Text}")]
    private partial void LogUserSaid(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Jarvis says: {Text}")]
    private partial void LogAssistantSaid(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Confirmation \"{Question}\" answered \"{Answer}\": {Confirmed}")]
    private partial void LogConfirmation(string question, string answer, bool confirmed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Nothing intelligible was transcribed")]
    private partial void LogNothingUnderstood();

    [LoggerMessage(Level = LogLevel.Error, Message = "Assistant turn failed")]
    private partial void LogTurnFailed(Exception exception);

    private sealed class VoiceConfirmation(VoicePipeline pipeline) : IUserConfirmation
    {
        public Task<bool> ConfirmAsync(string question, CancellationToken ct) => pipeline.ConfirmAsync(question, ct);
    }
}
