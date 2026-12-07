using Jarvis.Core.Audio;
using Jarvis.Core.Conversation;
using Jarvis.Core.Speech;
using Jarvis.Core.Vision;
using Jarvis.Infrastructure.Audio;
using Jarvis.Infrastructure.Llm;
using Jarvis.Infrastructure.Models;
using Jarvis.Infrastructure.SpeakerRecognition;
using Jarvis.Infrastructure.SpeechToText;
using Jarvis.Infrastructure.TextToSpeech;
using Jarvis.Infrastructure.VoiceActivity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OllamaSharp;

namespace Jarvis.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddJarvisInfrastructure(this IServiceCollection services)
    {
        services.AddValidatedOptions<ModelsOptions>(ModelsOptions.SectionName);
        services.AddValidatedOptions<AudioOptions>(AudioOptions.SectionName);
        services.AddValidatedOptions<OllamaOptions>(OllamaOptions.SectionName);
        services.AddModelOptions<VoiceActivityOptions>(VoiceActivityOptions.SectionName);
        services.AddModelOptions<WhisperOptions>(WhisperOptions.SectionName);
        services.AddModelOptions<TextToSpeechOptions>(TextToSpeechOptions.SectionName);
        services.AddValidatedOptions<SpeakerOptions>(SpeakerOptions.SectionName)
            .PostConfigure<IOptions<ModelsOptions>>((options, models) => options.Resolve(models.Value));

        services.AddSingleton<IAudioInput, NAudioMicrophone>();
        services.AddSingleton<IAudioOutput, NAudioSpeaker>();
        services.AddSingleton<IAudioDucker, AudioSessionDucker>();
        services.AddSingleton<IVoiceActivityDetector, SileroVoiceActivityDetector>();
        services.AddSingleton<ISpeechToText, WhisperSpeechToText>();
        services.AddSingleton<ISpeakerVerifier, SherpaSpeakerVerifier>();
        services.AddSingleton<IOllamaApiClient>(provider =>
        {
            var ollama = provider.GetRequiredService<IOptions<OllamaOptions>>().Value;
            return new OllamaApiClient(ollama.Endpoint, ollama.Model);
        });
        services.AddSingleton<OllamaServer>();
        services.AddSingleton<IConversationEngine, OllamaConversationEngine>();
        services.AddSingleton<IVisionModel, OllamaVisionModel>();
        services.AddSingleton<ITextToSpeech, SupertonicTextToSpeech>();

        return services;
    }

    private static OptionsBuilder<TOptions> AddValidatedOptions<TOptions>(this IServiceCollection services, string sectionName)
        where TOptions : class =>
        services.AddOptions<TOptions>()
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

    private static void AddModelOptions<TOptions>(this IServiceCollection services, string sectionName)
        where TOptions : class, IModelOptions
    {
        services.AddValidatedOptions<TOptions>(sectionName)
            .PostConfigure<IOptions<ModelsOptions>>((options, models) => options.ModelPath = models.Value.Resolve(options.ModelPath));

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TOptions>, ModelPathValidator<TOptions>>());
    }
}
