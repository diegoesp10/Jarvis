using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Jarvis.Core.Speech.Speakers;
using Jarvis.Infrastructure.Audio;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SherpaOnnx;

namespace Jarvis.Infrastructure.SpeakerRecognition;

internal sealed partial class SherpaSpeakerVerifier : ISpeakerVerifier, IDisposable
{
    private const int MaxWindows = 12;

    private static readonly TimeSpan Window = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan WindowHop = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan AdaptMinSpeech = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan AdaptInterval = TimeSpan.FromMinutes(1);

    private readonly SpeakerOptions settings;
    private readonly VoiceProfilePolicy policy;
    private readonly string capture;
    private readonly TimeProvider timeProvider;
    private readonly ILogger logger;
    private readonly VoiceprintFile file;
    private readonly string modelName;
    private readonly SpeakerEmbeddingExtractor? extractor;
    private readonly Lock extracting = new();
    private readonly Lock updating = new();
    private VoiceProfile? profile;
    private long? lastAdaptation;

    public SherpaSpeakerVerifier(
        IOptions<SpeakerOptions> options,
        IOptions<AudioOptions> audio,
        TimeProvider timeProvider,
        ILogger<SherpaSpeakerVerifier> logger)
    {
        settings = options.Value;
        policy = settings.Policy;
        capture = audio.Value.CaptureProfile;
        this.timeProvider = timeProvider;
        this.logger = logger;
        file = new VoiceprintFile(settings.VoiceprintPath);
        modelName = Path.GetFileName(settings.ModelPath);

        if (!File.Exists(settings.ModelPath))
        {
            LogDisabled(logger, settings.ModelPath);
            return;
        }

        extractor = new SpeakerEmbeddingExtractor(new SpeakerEmbeddingExtractorConfig
        {
            Model = settings.ModelPath,
            NumThreads = settings.NumThreads,
            Provider = "cpu",
        });
        profile = LoadProfile(extractor.Dim);
        LogReady(logger, modelName, profile?.Templates.Count ?? 0, profile?.Threshold ?? settings.Threshold);
    }

    public bool IsAvailable => extractor is not null;

    public bool IsEnrolled => Volatile.Read(ref profile) is not null;

    public SpeakerMatch Identify(AudioClip speech)
    {
        if (Volatile.Read(ref profile) is not { } owner || speech.Duration < settings.MinSpeech || BestMatch(owner, speech) is not { } best)
            return SpeakerMatch.Unknown;

        if (!owner.Accepts(best.Score))
        {
            LogStranger(best.Score, owner.Threshold, speech.Duration.TotalSeconds);
            return SpeakerMatch.Stranger;
        }

        LogOwner(best.Score, owner.Threshold, speech.Duration.TotalSeconds);
        if (speech.Duration >= AdaptMinSpeech)
            Adapt(owner, best);

        return SpeakerMatch.Owner;
    }

    public Task<EnrollmentResult> EnrollAsync(IReadOnlyList<AudioClip> samples, EnrollmentMode mode, CancellationToken ct) =>
        Task.Run(() => Enroll(samples, mode), ct);

    public void Dispose() => extractor?.Dispose();

    private EnrollmentResult Enroll(IReadOnlyList<AudioClip> samples, EnrollmentMode mode)
    {
        if (extractor is null)
            throw new InvalidOperationException("Speaker recognition is not available: its model file is missing.");

        var embeddings = samples.Where(sample => sample.Duration >= settings.MinSpeech).Select(Embed).OfType<float[]>().ToList();
        var now = timeProvider.GetLocalNow();
        lock (updating)
        {
            var current = Volatile.Read(ref profile);
            var enrollment = mode == EnrollmentMode.Extend && current is not null
                ? current.Extend(embeddings, policy, now)
                : VoiceProfile.Enroll(embeddings, policy, now);

            file.Save(ToVoiceprint(enrollment.Profile, now));
            Volatile.Write(ref profile, enrollment.Profile);
            LogEnrolled(mode, enrollment.Accepted, enrollment.Rejected, enrollment.Profile.Templates.Count, enrollment.Profile.Threshold);
            return new EnrollmentResult(enrollment.Accepted, enrollment.Rejected, enrollment.Profile.Templates.Count);
        }
    }

    private Match? BestMatch(VoiceProfile owner, AudioClip speech)
    {
        Match? best = null;
        foreach (var window in SpeechWindows.Of(speech, Window, WindowHop, MaxWindows))
        {
            if (Embed(window) is not { } embedding)
                continue;

            var score = owner.Score(embedding);
            if (best is null || score > best.Score)
                best = new Match(embedding, score);
        }

        return best;
    }

    private void Adapt(VoiceProfile owner, Match best)
    {
        lock (updating)
        {
            if (lastAdaptation is { } last && timeProvider.GetElapsedTime(last) < AdaptInterval)
                return;

            if (!ReferenceEquals(Volatile.Read(ref profile), owner)
                || owner.Adapt(best.Embedding, best.Score, policy, timeProvider.GetLocalNow()) is not { } adapted)
            {
                return;
            }

            lastAdaptation = timeProvider.GetTimestamp();
            Volatile.Write(ref profile, adapted);
            TrySave(adapted);
            LogAdapted(best.Score, adapted.Templates.Count);
        }
    }

    private void TrySave(VoiceProfile adapted)
    {
        try
        {
            file.Save(ToVoiceprint(adapted, timeProvider.GetLocalNow()));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogNotSaved(ex);
        }
    }

    private float[]? Embed(AudioClip speech)
    {
        lock (extracting)
        {
            using var stream = extractor!.CreateStream();
            stream.AcceptWaveform(speech.SampleRate, speech.Samples.ToArray());
            stream.InputFinished();
            return extractor.IsReady(stream) ? Embeddings.Normalize(extractor.Compute(stream)) : null;
        }
    }

    private Voiceprint ToVoiceprint(VoiceProfile owner, DateTimeOffset now) =>
        new(modelName, now, capture, owner.Threshold, owner.Templates);

    private VoiceProfile? LoadProfile(int dimension)
    {
        if (file.Load() is not { } saved)
            return null;

        var templates = saved.AllTemplates;
        if (saved.Model != modelName || templates.Count == 0 || templates.Any(template => template.Embedding.Length != dimension))
        {
            LogVoiceprintMismatch(logger, saved.Model, modelName);
            return null;
        }

        if (saved.Capture != capture)
        {
            LogCaptureChanged(logger, saved.Capture ?? AudioOptions.StandardCapture, capture);
            return null;
        }

        return VoiceProfile.Restore(templates, saved.Threshold ?? settings.Threshold);
    }

    private sealed record Match(float[] Embedding, float Score);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Speaker recognition is off: no model at {ModelPath}. Jarvis obeys any voice.")]
    private static partial void LogDisabled(ILogger logger, string modelPath);

    [LoggerMessage(Level = LogLevel.Information, Message = "Speaker recognition ready ({Model}); owner's voice samples: {Samples}, threshold {Threshold:0.00}")]
    private static partial void LogReady(ILogger logger, string model, int samples, float threshold);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Owner's voice (similarity {Similarity:0.00}, threshold {Threshold:0.00}, {Seconds:0.0} s)")]
    private partial void LogOwner(float similarity, float threshold, double seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Not the owner's voice (similarity {Similarity:0.00}, threshold {Threshold:0.00}, {Seconds:0.0} s)")]
    private partial void LogStranger(float similarity, float threshold, double seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Voice {Mode}: kept {Accepted} phrases, discarded {Rejected}; {Samples} samples, threshold {Threshold:0.00}")]
    private partial void LogEnrolled(EnrollmentMode mode, int accepted, int rejected, int samples, float threshold);

    [LoggerMessage(Level = LogLevel.Information, Message = "Learned a new sample of the owner's voice (similarity {Similarity:0.00}); {Samples} samples")]
    private partial void LogAdapted(float similarity, int samples);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not save the owner's voice")]
    private partial void LogNotSaved(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The saved voiceprint was made with {SavedModel}, not {Model}: the owner's voice must be learned again")]
    private static partial void LogVoiceprintMismatch(ILogger logger, string savedModel, string model);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The owner's voice was learned with {SavedCapture} microphone audio and Jarvis now uses {Capture}: it obeys any voice until the owner says \"Jarvis, aprende mi voz\" again")]
    private static partial void LogCaptureChanged(ILogger logger, string savedCapture, string capture);
}
