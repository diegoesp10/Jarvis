using System.Collections.Frozen;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Jarvis.Core.Conversation;
using Jarvis.Core.Tools;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;
using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal sealed partial class OllamaConversationEngine : IConversationEngine, IAsyncDisposable
{
    private const string OllamaUnavailable = "No consigo arrancar Ollama, así que ahora mismo no puedo pensar.";

    private static readonly TimeSpan UnloadTimeout = TimeSpan.FromSeconds(3);
    private static readonly Dictionary<string, object?> NoArguments = [];

    private readonly IOllamaApiClient client;
    private readonly OllamaServer server;
    private readonly OllamaOptions settings;
    private readonly RequestOptions sampling;
    private readonly TimeProvider timeProvider;
    private readonly ILogger logger;
    private readonly FrozenDictionary<string, IAssistantTool> tools;
    private readonly Tool[] toolDefinitions;
    private readonly ConversationHistory history;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly CancellationTokenSource lifetime = new();
    private readonly Task warmUp;

    public OllamaConversationEngine(
        IOllamaApiClient client,
        OllamaServer server,
        IOptions<OllamaOptions> options,
        IEnumerable<IAssistantTool> tools,
        TimeProvider timeProvider,
        ILogger<OllamaConversationEngine> logger)
    {
        this.client = client;
        this.server = server;
        this.timeProvider = timeProvider;
        this.logger = logger;
        settings = options.Value;
        sampling = new RequestOptions { Temperature = settings.Temperature, TopP = settings.TopP, NumCtx = settings.ContextLength };
        this.tools = tools.ToFrozenDictionary(tool => tool.Name, StringComparer.Ordinal);
        toolDefinitions = [.. this.tools.Values.Select(OllamaToolDefinitions.Create)];
        history = new ConversationHistory(
            settings.SystemPrompt,
            DemonstrationTranscript.Create(settings.Demonstrations, this.tools.Keys.ToFrozenSet(StringComparer.Ordinal)),
            settings.MaxHistoryTurns);

        warmUp = WarmUpAsync(lifetime.Token);
    }

    public async IAsyncEnumerable<string> AskAsync(
        string userMessage,
        ToolContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userMessage);

        await warmUp;
        await EnsureServerAsync(ct);
        await gate.WaitAsync(ct);
        try
        {
            List<Message> turn = [new(ChatRole.User, StampWithLocalTime(userMessage))];
            for (var round = 0; ; round++)
            {
                var allowTools = round < settings.MaxToolRounds;
                var reply = new MessageBuilder();
                await foreach (var chunk in client.ChatAsync(CreateRequest(turn, allowTools), ct))
                {
                    if (chunk?.Message is not { } delta)
                        continue;

                    reply.Append(chunk);
                    if (!string.IsNullOrEmpty(delta.Content))
                        yield return delta.Content;
                }

                var message = reply.ToMessage();
                turn.Add(message);
                if (!allowTools || message.ToolCalls is not { } calls || !calls.Any())
                    break;

                foreach (var call in calls)
                    turn.Add(await InvokeToolAsync(call, context, ct));
            }

            history.Commit(turn);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ResetAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            history.Clear();
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await lifetime.CancelAsync();
        await warmUp;
        await UnloadAsync();

        lifetime.Dispose();
        gate.Dispose();
    }

    private ChatRequest CreateRequest(IEnumerable<Message> turn, bool allowTools) => new()
    {
        Model = settings.Model,
        Messages = [.. history.Messages, .. turn],
        Tools = allowTools && toolDefinitions.Length > 0 ? toolDefinitions : null,
        Options = sampling,
        Think = new ThinkValue(settings.Think),
        KeepAlive = settings.KeepAlive,
        Stream = true,
    };

    private string StampWithLocalTime(string userMessage) =>
        $"[{timeProvider.GetLocalNow().ToString("f", CultureInfo.CurrentCulture)}] {userMessage}";

    private async Task<Message> InvokeToolAsync(Message.ToolCall call, ToolContext context, CancellationToken ct)
    {
        var name = call.Function?.Name ?? string.Empty;
        var result = await RunToolAsync(name, call.Function?.Arguments ?? NoArguments, context, ct);
        return new Message(ChatRole.Tool, result) { ToolName = name };
    }

    private async Task<string> RunToolAsync(
        string name,
        IDictionary<string, object?> arguments,
        ToolContext context,
        CancellationToken ct)
    {
        if (!tools.TryGetValue(name, out var tool))
        {
            LogUnknownTool(logger, name);
            return $"Error: there is no tool named '{name}'.";
        }

        var json = JsonSerializer.SerializeToElement(arguments, ToolJson.SerializerOptions);
        try
        {
            var result = await tool.InvokeAsync(json, context, ct);
            LogToolInvoked(logger, name, json, result);
            return result;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogToolFailed(logger, name, json, ex);
            return $"Error: {ex.Message}";
        }
    }

    private async Task EnsureServerAsync(CancellationToken ct)
    {
        try
        {
            await server.EnsureRunningAsync(ct);
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or HttpRequestException or Win32Exception)
        {
            throw new AssistantUnavailableException(OllamaUnavailable, ex);
        }
    }

    private async Task WarmUpAsync(CancellationToken ct)
    {
        try
        {
            await server.EnsureRunningAsync(ct);
            var stopwatch = Stopwatch.StartNew();
            await DrainAsync(client.GenerateAsync(new GenerateRequest { Model = settings.Model, KeepAlive = settings.KeepAlive, Options = sampling }, ct));
            LogModelLoaded(logger, settings.Model, stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogWarmUpFailed(logger, settings.Model, settings.Endpoint, ex);
        }
    }

    private async Task UnloadAsync()
    {
        using var timeout = new CancellationTokenSource(UnloadTimeout);
        try
        {
            await DrainAsync(client.GenerateAsync(new GenerateRequest { Model = settings.Model, KeepAlive = "0" }, timeout.Token));
        }
        catch (Exception ex)
        {
            LogUnloadFailed(logger, settings.Model, ex);
        }
    }

    private static async Task DrainAsync<T>(IAsyncEnumerable<T> responses)
    {
        await foreach (var _ in responses)
        {
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Ollama model {Model} loaded in {ElapsedMs} ms")]
    private static partial void LogModelLoaded(ILogger logger, string model, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not load Ollama model {Model} from {Endpoint}")]
    private static partial void LogWarmUpFailed(ILogger logger, string model, Uri endpoint, Exception exception);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Could not unload Ollama model {Model}")]
    private static partial void LogUnloadFailed(ILogger logger, string model, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Tool {Tool}({Arguments}) returned: {Result}")]
    private static partial void LogToolInvoked(ILogger logger, string tool, JsonElement arguments, string result);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Tool {Tool}({Arguments}) failed")]
    private static partial void LogToolFailed(ILogger logger, string tool, JsonElement arguments, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The model called an unknown tool: {Tool}")]
    private static partial void LogUnknownTool(ILogger logger, string tool);
}
