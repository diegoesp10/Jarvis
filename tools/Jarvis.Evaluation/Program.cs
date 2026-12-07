using System.Text;
using Jarvis.Actions;
using Jarvis.Evaluation;
using Jarvis.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

Console.OutputEncoding = Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

builder.Logging.AddFilter(category: null, LogLevel.Warning);
builder.Services
    .AddJarvisInfrastructure()
    .AddJarvisActions()
    .AddJarvisEvaluation();

var host = builder.Build();
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, press) =>
{
    press.Cancel = true;
    cancellation.Cancel();
};

try
{
    return await host.Services.GetRequiredService<EvaluationSession>().RunAsync(cancellation.Token);
}
finally
{
    if (host is IAsyncDisposable asyncHost)
        await asyncHost.DisposeAsync();
    else
        host.Dispose();
}
