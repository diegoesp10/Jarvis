using Jarvis.Core.Speech;
using Jarvis.Core.Tools;
using Jarvis.Evaluation.Running;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Jarvis.Evaluation;

internal static class EvaluationServiceCollectionExtensions
{
    public static IServiceCollection AddJarvisEvaluation(this IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<ISpeakerVerifier, NoSpeakerVerification>());
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<CallRecorder>();
        services.AddSingleton<EvaluationRunner>();
        services.AddSingleton<EvaluationSession>();
        services.AddOptions<EvaluationOptions>()
            .BindConfiguration(EvaluationOptions.SectionName)
            .ValidateDataAnnotations();

        RecordToolCallsInsteadOfRunning(services);
        return services;
    }

    private static void RecordToolCallsInsteadOfRunning(IServiceCollection services)
    {
        var tools = services.Where(descriptor => descriptor.ServiceType == typeof(IAssistantTool)).ToList();
        foreach (var tool in tools)
        {
            var type = tool.ImplementationType
                ?? throw new InvalidOperationException("Every assistant tool must be registered by type so it can be evaluated.");

            services.Remove(tool);
            services.AddSingleton<IAssistantTool>(provider => new RecordingTool(
                (IAssistantTool)ActivatorUtilities.CreateInstance(provider, type),
                provider.GetRequiredService<CallRecorder>()));
        }
    }
}
