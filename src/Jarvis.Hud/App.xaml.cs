using System.Windows;
using System.Windows.Threading;
using Jarvis.Actions;
using Jarvis.Core;
using Jarvis.Core.Pipeline;
using Jarvis.Hud.Hosting;
using Jarvis.Hud.ViewModels;
using Jarvis.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jarvis.Hud;

public partial class App
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    private IHost? host;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        host = CreateHost(e.Args, Dispatcher);
        MainWindow = host.Services.GetRequiredService<MainWindow>();
        MainWindow.Show();

        _ = StartAssistantAsync(host, host.Services.GetRequiredService<MainViewModel>());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (host is not null)
            Task.Run(() => StopAsync(host)).GetAwaiter().GetResult();

        base.OnExit(e);
    }

    private static IHost CreateHost(string[] args, Dispatcher dispatcher)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        });

        if (builder.Configuration.GetValue<bool>(LogConsole.SettingKey) && LogConsole.TryOpen())
        {
            builder.Logging.AddSimpleConsole(options =>
            {
                options.SingleLine = true;
                options.TimestampFormat = "HH:mm:ss ";
            });
        }

        builder.Services
            .AddJarvisCore()
            .AddJarvisInfrastructure()
            .AddJarvisActions()
            .AddHostedService<AssistantWorker>()
            .AddSingleton(dispatcher)
            .AddSingleton<MainViewModel>()
            .AddSingleton<MainWindow>();

        return builder.Build();
    }

    private static async Task StartAssistantAsync(IHost host, MainViewModel viewModel)
    {
        try
        {
            await Task.Run(() => host.StartAsync());
        }
        catch (Exception ex)
        {
            viewModel.ReportStartupFailure(ex);
        }
    }

    private static async Task StopAsync(IHost host)
    {
        using var timeout = new CancellationTokenSource(ShutdownTimeout);
        try
        {
            await host.StopAsync(timeout.Token);
        }
        finally
        {
            if (host is IAsyncDisposable asyncDisposable)
                await asyncDisposable.DisposeAsync();
            else
                host.Dispose();
        }
    }
}
