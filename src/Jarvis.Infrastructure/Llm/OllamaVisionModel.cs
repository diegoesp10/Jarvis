using System.Diagnostics;
using System.Text;
using Jarvis.Core.Vision;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;
using OllamaSharp.Models.Chat;

namespace Jarvis.Infrastructure.Llm;

internal sealed partial class OllamaVisionModel(
    IOllamaApiClient client,
    IOptions<OllamaOptions> options,
    ILogger<OllamaVisionModel> logger) : IVisionModel
{
    private const string ScreenshotInstructions =
        "You look at a screenshot of a Windows PC for a voice assistant that controls it. Answer the question briefly and "
        + "precisely. Quote the exact visible text of the buttons, links, fields, tabs and menus you mention and say where "
        + "they are on the screen. Never invent anything that is not visible.";

    private const string PictureInstructions =
        "You look at a picture from the user's files for a voice assistant. Answer the question briefly and precisely: say "
        + "what it shows, count things when asked and quote any visible text exactly. Never invent anything that is not visible.";

    private readonly OllamaOptions settings = options.Value;

    public async Task<string> DescribeAsync(ReadOnlyMemory<byte> image, ImageKind kind, string question, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);

        var stopwatch = Stopwatch.StartNew();
        var answer = new StringBuilder();
        await foreach (var chunk in client.ChatAsync(CreateRequest(image, kind, question), ct))
        {
            if (chunk?.Message?.Content is { Length: > 0 } content)
                answer.Append(content);
        }

        LogDescribed(image.Length, kind, stopwatch.ElapsedMilliseconds);
        return answer.ToString().Trim();
    }

    private ChatRequest CreateRequest(ReadOnlyMemory<byte> image, ImageKind kind, string question) => new()
    {
        Model = settings.VisionModel ?? settings.Model,
        Messages =
        [
            new Message(ChatRole.System, kind == ImageKind.Picture ? PictureInstructions : ScreenshotInstructions),
            new Message(ChatRole.User, question) { Images = [Convert.ToBase64String(image.Span)] },
        ],
        Options = new RequestOptions { Temperature = settings.Temperature, TopP = settings.TopP, NumCtx = settings.ContextLength },
        Think = new ThinkValue(false),
        KeepAlive = settings.KeepAlive,
        Stream = true,
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "Looked at a {Bytes}-byte {Kind} in {ElapsedMs} ms")]
    private partial void LogDescribed(int bytes, ImageKind kind, long elapsedMs);
}
