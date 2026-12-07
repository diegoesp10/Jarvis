using Jarvis.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Jarvis.Core;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddJarvisCore(this IServiceCollection services)
    {
        services.AddOptions<PipelineOptions>()
            .BindConfiguration(PipelineOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AssistantActivity>();
        services.AddSingleton<Hearing>();
        services.AddSingleton<IVoicePipeline, VoicePipeline>();

        return services;
    }
}
