using Jarvis.Actions;
using Jarvis.Core;
using Jarvis.Core.Pipeline;
using Jarvis.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Services
    .AddJarvisCore()
    .AddJarvisInfrastructure()
    .AddJarvisActions()
    .AddHostedService<AssistantWorker>();

await builder.Build().RunAsync();
