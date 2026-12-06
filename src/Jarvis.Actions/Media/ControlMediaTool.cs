using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Media;

internal sealed record ControlMediaArguments([Description("What to do with the music or video that is playing.")] MediaAction Action);

internal sealed class ControlMediaTool(IMediaKeys keys) : AssistantTool<ControlMediaArguments>
{
    public override string Name => "control_media";

    public override string Description =>
        "Controls the music or video that is playing: play or pause, next or previous track, or stop.";

    protected override Task<string> ExecuteAsync(ControlMediaArguments args, ToolContext context, CancellationToken ct)
    {
        keys.Press(args.Action);
        return Task.FromResult($"Sent the {args.Action} media key.");
    }
}
