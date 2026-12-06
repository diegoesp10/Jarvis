using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Volume;

internal sealed record SetVolumeArguments([Description("Volume level from 0 to 100.")] int Level);

internal sealed class SetVolumeTool(ISystemVolume volume) : AssistantTool<SetVolumeArguments>
{
    public override string Name => "set_volume";

    public override string Description => "Sets the computer's sound volume to an exact level.";

    protected override Task<string> ExecuteAsync(SetVolumeArguments args, ToolContext context, CancellationToken ct)
    {
        var level = Math.Clamp(args.Level, 0, 100);
        volume.SetLevel(level);
        if (level > 0)
            volume.SetMuted(false);

        return Task.FromResult($"Volume set to {level}%.");
    }
}
