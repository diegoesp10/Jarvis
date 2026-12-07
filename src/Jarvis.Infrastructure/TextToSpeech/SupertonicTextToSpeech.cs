using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Jarvis.Infrastructure.Models;
using Microsoft.Extensions.Options;
using SherpaOnnx;

namespace Jarvis.Infrastructure.TextToSpeech;

internal sealed class SupertonicTextToSpeech : ITextToSpeech, IDisposable
{
    private static readonly OfflineTtsCallbackProgressWithArg KeepGenerating = (_, _, _, _) => 1;

    private readonly OfflineTts tts;
    private readonly OfflineTtsGenerationConfig generation;
    private readonly bool speaksSpanish;
    private readonly Lock gate = new();

    public SupertonicTextToSpeech(IOptions<TextToSpeechOptions> options)
    {
        var settings = options.Value;
        speaksSpanish = settings.Language == "es";
        tts = new OfflineTts(CreateConfig(settings));

        if (tts.NumSpeakers > 0 && settings.SpeakerId >= tts.NumSpeakers)
        {
            tts.Dispose();
            throw new OptionsValidationException(
                nameof(TextToSpeechOptions), typeof(TextToSpeechOptions),
                [$"SpeakerId {settings.SpeakerId} does not exist: this voice model has {tts.NumSpeakers} speakers (0-{tts.NumSpeakers - 1})."]);
        }

        generation = new OfflineTtsGenerationConfig
        {
            Sid = settings.SpeakerId,
            Speed = settings.Speed,
            NumSteps = settings.NumSteps,
        };
        generation.Extra["lang"] = settings.Language;
    }

    public Task<AudioClip> SynthesizeAsync(string text, CancellationToken ct) =>
        Task.Run(() => Synthesize(text), ct);

    public void Dispose() => tts.Dispose();

    private AudioClip Synthesize(string text)
    {
        lock (gate)
        {
            var audio = tts.GenerateWithConfig(speaksSpanish ? SpanishNumbers.Verbalize(text) : text, generation, KeepGenerating);
            try
            {
                return audio.NumSamples > 0
                    ? new AudioClip(audio.Samples, audio.SampleRate)
                    : throw new InvalidOperationException($"The voice produced no audio for \"{text}\".");
            }
            finally
            {
                audio.Dispose();
            }
        }
    }

    private static OfflineTtsConfig CreateConfig(TextToSpeechOptions settings)
    {
        var directory = settings.ModelPath;

        var config = new OfflineTtsConfig();
        config.Model.Supertonic.DurationPredictor = ModelFiles.Find(directory, "duration_predictor*.onnx");
        config.Model.Supertonic.TextEncoder = ModelFiles.Find(directory, "text_encoder*.onnx");
        config.Model.Supertonic.VectorEstimator = ModelFiles.Find(directory, "vector_estimator*.onnx");
        config.Model.Supertonic.Vocoder = ModelFiles.Find(directory, "vocoder*.onnx");
        config.Model.Supertonic.TtsJson = Path.Combine(directory, "tts.json");
        config.Model.Supertonic.UnicodeIndexer = Path.Combine(directory, "unicode_indexer.bin");
        config.Model.Supertonic.VoiceStyle = Path.Combine(directory, "voice.bin");
        config.Model.NumThreads = settings.NumThreads;
        config.Model.Provider = "cpu";
        return config;
    }
}
