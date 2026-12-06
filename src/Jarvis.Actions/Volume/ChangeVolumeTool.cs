using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Volume;

internal sealed record ChangeVolumeArguments(
    [Description("Whether to turn the volume up or down.")] VolumeDirection Direction,
    [Description("Percentage points to change it by.")] int Step = ChangeVolumeTool.DefaultStep);

internal sealed class ChangeVolumeTool(ISystemVolume volume) : AssistantTool<ChangeVolumeArguments>
{
    public const int DefaultStep = 10;

    public override string Name => "change_volume";

    public override string Description => "Turns the computer's sound volume up or down.";

    protected override Task<string> ExecuteAsync(ChangeVolumeArguments args, ToolContext context, CancellationToken ct)
    {
        var current = volume.Read();
        var step = Math.Abs(args.Step);
        var level = Math.Clamp(args.Direction == VolumeDirection.Up ? current.Level + step : current.Level - step, 0, 100);
        volume.SetLevel(level);
        if (args.Direction == VolumeDirection.Up)
            volume.SetMuted(false);

        return Task.FromResult($"Volume changed from {current.Level}% to {level}%.");
    }
}
