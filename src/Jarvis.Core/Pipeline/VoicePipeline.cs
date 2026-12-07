using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Jarvis.Core.Pipeline;

public sealed partial class VoicePipeline(
    Hearing hearing,
    IConversationEngine conversation,
    ITextToSpeech textToSpeech,
    IAudioOutput speaker,
    IAudioDucker ducker,
    AssistantActivity activity,
    IOptions<PipelineOptions> options,
    TimeProvider timeProvider,
    ILogger<VoicePipeline> logger) : IVoicePipeline
{
    private readonly PipelineOptions settings = options.Value;
    private AudioClip? acknowledgement;

    public async Task RunAsync(CancellationToken ct)
    {
        try
        {
            while (true)
            {
                await using (var session = hearing.Open(ct))
                    await ServeAsync(session, ct);

                await Task.Delay(settings.ErrorBackoff, timeProvider, ct);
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

    private async Task ServeAsync(Hearing.Session session, CancellationToken ct)
    {
        var dialogue = new VoiceDialogue(this, session);
        var tools = new ToolContext(dialogue, dialogue);
        while (!session.HasEnded)
        {
            try
            {
                if (await WaitForWakeWordAsync(session, ct) is { } request)
                    await HoldConversationAsync(request, session, tools, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                await RecoverAsync(ex, ct);
            }
        }
    }

    private async Task HoldConversationAsync(string request, Hearing.Session session, ToolContext tools, CancellationToken ct)
    {
        using var ducking = ducker.Duck();
        try
        {
            var next = request.Length > 0 ? request : await ListenAfterAcknowledgementAsync(session, ct);
            while (next is not null)
                next = await ConverseAsync(next, session, tools, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            await RecoverAsync(ex, ct);
        }
    }

    private async Task RecoverAsync(Exception failure, CancellationToken ct)
    {
        LogTurnFailed(failure);
        await ReportFailureAsync(failure, ct);
        await Task.Delay(settings.ErrorBackoff, timeProvider, ct);
    }

    private async Task ReportFailureAsync(Exception failure, CancellationToken ct)
    {
        var message = failure is AssistantUnavailableException unavailable ? unavailable.SpokenReason : settings.FailureMessage;
        activity.ReportTone(ConversationTone.Alert);
        activity.ReportProblem(message);
        try
        {
            await SpeakAsync(message, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogFailureNotSpoken(ex);
        }
    }

    private Task<string?> WaitForWakeWordAsync(Hearing.Session session, CancellationToken ct)
    {
        activity.ReportState(AssistantState.WaitingForWakeWord);
        activity.ReportTone(ConversationTone.Neutral);
        return session.WaitForWakeWordAsync(ct);
    }

    private async Task<string?> ListenAfterAcknowledgementAsync(Hearing.Session session, CancellationToken ct)
    {
        await AcknowledgeAsync(ct);
        var heard = await ListenAsync(session, settings.ListenTimeout, ct);
        return heard is null ? null : hearing.WithoutWakeWord(heard.Text);
    }

    private async Task<string?> ConverseAsync(string request, Hearing.Session session, ToolContext tools, CancellationToken ct)
    {
        if (FreshStartCommand.IsFreshStart(request))
        {
            await StartAfreshAsync(request, ct);
            return await ListenForFollowUpAsync(session, ct);
        }

        if (await RespondAsync(request, session, tools, ct) is { } interruption)
        {
            var said = hearing.RequestIn(interruption.Text);
            if (said.Length > 0 && !StopCommand.IsStop(said))
            {
                LogInterrupted(said);
                return said;
            }

            LogStopped();
        }

        return await ListenForFollowUpAsync(session, ct);
    }

    private async Task<string?> ListenForFollowUpAsync(Hearing.Session session, CancellationToken ct)
    {
        if (settings.FollowUpWindow <= TimeSpan.Zero)
            return null;

        if (await ListenAsync(session, settings.FollowUpWindow, ct) is not { } heard)
            return null;

        var request = hearing.WithoutWakeWord(heard.Text);
        return StopCommand.IsStop(request) ? null : request;
    }

    private Task<Heard?> ListenAsync(Hearing.Session session, TimeSpan timeout, CancellationToken ct)
    {
        session.Flush();
        activity.ReportState(AssistantState.Listening);
        return session.ListenAsync(timeout, fromAnyone: false, ct);
    }

    private async Task AcknowledgeAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(settings.WakeAcknowledgement))
            return;

        acknowledgement ??= await textToSpeech.SynthesizeAsync(settings.WakeAcknowledgement, ct);
        activity.ReportState(AssistantState.Speaking);
        await speaker.PlayAsync(acknowledgement, ct);
    }

    private async Task StartAfreshAsync(string request, CancellationToken ct)
    {
        activity.ReportTone(ConversationTone.Neutral);
        activity.ReportTranscript(Speaker.User, request);
        LogUserSaid(request);

        await conversation.ResetAsync(ct);
        LogConversationReset();
        await SpeakAsync(settings.FreshStartReply, ct);
    }

    private async Task<Heard?> RespondAsync(string request, Hearing.Session session, ToolContext tools, CancellationToken ct)
    {
        activity.ReportState(AssistantState.Thinking);
        activity.ReportTone(ConversationTone.Neutral);
        activity.ReportTranscript(Speaker.User, request);
        LogUserSaid(request);

        return await session.ReplyWhileListeningAsync(token => SpeakReplyAsync(request, tools, token), ct);
    }

    private async Task SpeakReplyAsync(string request, ToolContext tools, CancellationToken ct)
    {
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

    private async Task<bool> ConfirmAsync(Hearing.Session session, string question, CancellationToken ct)
    {
        activity.ReportTone(ConversationTone.Alert);
        var answer = await AskAsync(session, question, fromAnyone: false, ct);
        var confirmed = answer is not null && Affirmation.IsYes(answer.Text);
        LogConfirmation(question, answer?.Text ?? string.Empty, confirmed);
        return confirmed;
    }

    private async Task<AudioClip?> RecordAsync(Hearing.Session session, string prompt, CancellationToken ct) =>
        (await AskAsync(session, prompt, fromAnyone: true, ct))?.Audio;

    private async Task<Heard?> AskAsync(Hearing.Session session, string question, bool fromAnyone, CancellationToken ct)
    {
        await SpeakAsync(question, ct);
        var answer = session.ExpectAnswerAsync(settings.ListenTimeout, fromAnyone, ct);
        activity.ReportState(AssistantState.Listening);

        var heard = await answer;
        if (heard is not null)
            activity.ReportTranscript(Speaker.User, heard.Text);

        activity.ReportState(AssistantState.Thinking);
        return heard;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User asked: {Text}")]
    private partial void LogUserSaid(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Jarvis says: {Text}")]
    private partial void LogAssistantSaid(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Confirmation \"{Question}\" answered \"{Answer}\": {Confirmed}")]
    private partial void LogConfirmation(string question, string answer, bool confirmed);

    [LoggerMessage(Level = LogLevel.Information, Message = "Interrupted by a new request: {Text}")]
    private partial void LogInterrupted(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Stopped talking because the user asked")]
    private partial void LogStopped();

    [LoggerMessage(Level = LogLevel.Information, Message = "Conversation history cleared because the user asked to start afresh")]
    private partial void LogConversationReset();

    [LoggerMessage(Level = LogLevel.Error, Message = "Assistant turn failed")]
    private partial void LogTurnFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not tell the user that the turn failed")]
    private partial void LogFailureNotSpoken(Exception exception);

    private sealed class VoiceDialogue(VoicePipeline pipeline, Hearing.Session session) : IUserConfirmation, IVoiceRecorder
    {
        public Task<bool> ConfirmAsync(string question, CancellationToken ct) => pipeline.ConfirmAsync(session, question, ct);

        public Task<AudioClip?> RecordAsync(string prompt, CancellationToken ct) => pipeline.RecordAsync(session, prompt, ct);
    }
}
