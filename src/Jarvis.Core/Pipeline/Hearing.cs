using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Jarvis.Core.Pipeline;

public sealed record Heard(string Text, AudioClip Audio, SpeakerMatch Speaker);

public sealed partial class Hearing(
    IAudioInput microphone,
    IVoiceActivityDetector voiceActivity,
    ISpeechToText speechToText,
    ISpeakerVerifier speakers,
    IOptions<PipelineOptions> options,
    AssistantActivity activity,
    TimeProvider timeProvider,
    ILogger<Hearing> logger)
{
    private readonly IAudioInput microphone = microphone;
    private readonly IVoiceActivityDetector voiceActivity = voiceActivity;
    private readonly ISpeakerVerifier speakers = speakers;
    private readonly AssistantActivity activity = activity;
    private readonly TimeProvider timeProvider = timeProvider;
    private readonly PipelineOptions settings = options.Value;
    private readonly WakeWordMatcher wakeWord = new(options.Value.WakeWords);

    internal Session Open(CancellationToken ct) => new(this, ct);

    internal string WithoutWakeWord(string text) =>
        wakeWord.TryMatch(text, out var request) && request.Length > 0 ? request : text;

    internal string RequestIn(string text) => wakeWord.TryMatch(text, out var request) ? request : text;

    private bool TryFindWakeWord(string text, out string request)
    {
        if (!wakeWord.TryMatch(text, out var found))
        {
            request = string.Empty;
            return false;
        }

        request = found;
        LogWakeWordDetected(request);
        return true;
    }

    private SpeakerMatch Identify(AudioClip speech) => speakers.Identify(speech);

    private bool IsStranger(AudioClip speech, out SpeakerMatch match)
    {
        match = Identify(speech);
        if (match != SpeakerMatch.Stranger)
            return false;

        LogStrangerIgnored(speech.Duration.TotalSeconds);
        return true;
    }

    private async Task<Heard?> TranscribeAsync(AudioClip speech, SpeakerMatch speaker, CancellationToken ct)
    {
        var text = await speechToText.TranscribeAsync(speech, ct);
        if (text.Length == 0)
        {
            LogNothingUnderstood();
            return null;
        }

        LogHeard(text);
        return new Heard(text, speech, speaker);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Heard: {Text}")]
    private partial void LogHeard(string text);

    [LoggerMessage(Level = LogLevel.Information, Message = "Wake word detected (request: \"{Request}\")")]
    private partial void LogWakeWordDetected(string request);

    [LoggerMessage(Level = LogLevel.Information, Message = "Nothing said within {Timeout}")]
    private partial void LogListenTimedOut(TimeSpan timeout);

    [LoggerMessage(Level = LogLevel.Information, Message = "Nothing intelligible was transcribed")]
    private partial void LogNothingUnderstood();

    [LoggerMessage(Level = LogLevel.Information, Message = "Ignored {Seconds:0.0} s of speech that is not the owner's voice")]
    private partial void LogStrangerIgnored(double seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "The owner started talking: interrupting the reply")]
    private partial void LogOwnerInterrupted();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The microphone stopped")]
    private partial void LogMicrophoneStopped(Exception exception);
}
