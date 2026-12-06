using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Volume;

internal sealed record SetMuteArguments([Description("True to mute the sound, false to unmute it.")] bool Muted);

internal sealed class SetMuteTool(ISystemVolume volume) : AssistantTool<SetMuteArguments>
{
    public override string Name => "set_mute";

    public override string Description => "Mutes or unmutes the computer's sound.";

    protected override Task<string> ExecuteAsync(SetMuteArguments args, ToolContext context, CancellationToken ct)
    {
        volume.SetMuted(args.Muted);
        return Task.FromResult(args.Muted ? "Sound muted." : "Sound unmuted.");
    }
}
