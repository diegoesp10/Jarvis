using System.Diagnostics;
using System.Text;
using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace Jarvis.Infrastructure.SpeechToText;

internal sealed partial class WhisperSpeechToText : ISpeechToText, IDisposable
{
    private static readonly string[] KnownHallucinations = ["amara.org", "gracias por ver el video", "suscríbete al canal"];

    private readonly WhisperFactory factory;
    private readonly WhisperProcessor processor;
    private readonly SemaphoreSlim gate = new(1, 1);

    public WhisperSpeechToText(IOptions<WhisperOptions> options, ILogger<WhisperSpeechToText> logger)
    {
        var settings = options.Value;
        var stopwatch = Stopwatch.StartNew();

        factory = CreateFactory(settings);

        var builder = factory.CreateBuilder()
            .WithLanguage(settings.Language)
            .WithThreads(settings.Threads)
            .WithTemperature(0)
            .WithNoSpeechThreshold(0.6f);
        if (settings.BeamSize > 1)
            builder = builder.WithBeamSearchSamplingStrategy(beam => beam.WithBeamSize(settings.BeamSize));
        if (!string.IsNullOrWhiteSpace(settings.Prompt))
            builder = builder.WithPrompt(settings.Prompt);
        processor = builder.Build();

        processor.Process(new float[AudioFormat.InputSampleRate]);

        LogLoaded(logger, RuntimeOptions.LoadedLibrary?.ToString() ?? "unknown", stopwatch.ElapsedMilliseconds);
    }

    public async Task<string> TranscribeAsync(AudioClip audio, CancellationToken ct)
    {
        if (audio.SampleRate != AudioFormat.InputSampleRate)
            throw new ArgumentException($"Whisper needs {AudioFormat.InputSampleRate} Hz audio, got {audio.SampleRate} Hz.", nameof(audio));

        await gate.WaitAsync(ct);
        try
        {
            var text = new StringBuilder();
            await foreach (var segment in processor.ProcessAsync(audio.Samples, ct))
            {
                if (!IsNotSpeech(segment.Text))
                    text.Append(segment.Text);
            }

            return text.ToString().Trim();
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        processor.Dispose();
        factory.Dispose();
        gate.Dispose();
    }

    private static WhisperFactory CreateFactory(WhisperOptions settings)
    {
        try
        {
            return WhisperFactory.FromPath(settings.ModelPath, new WhisperFactoryOptions { UseGpu = settings.UseGpu });
        }
        catch (Exception ex) when (ex is FileNotFoundException or DllNotFoundException)
        {
            throw new InvalidOperationException(
                "Whisper's native runtime could not be loaded. With Whisper.net.Runtime.Cuda.Windows, install the " +
                "NVIDIA CUDA Toolkit 13 (it provides cublas64_13.dll); otherwise add the Whisper.net.Runtime (CPU) package.",
                ex);
        }
    }

    private static bool IsNotSpeech(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length == 0
            || (trimmed[0] is '[' or '(' && trimmed[^1] is ']' or ')')
            || KnownHallucinations.Any(hallucination => trimmed.Contains(hallucination, StringComparison.OrdinalIgnoreCase));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Whisper ready on {Runtime} in {ElapsedMs} ms")]
    private static partial void LogLoaded(ILogger logger, string runtime, long elapsedMs);
}
