using Jarvis.Core.Tools;

namespace Jarvis.Actions.Power;

internal sealed class LockComputerTool(IPowerControl power) : AssistantTool<NoArguments>
{
    public override string Name => "lock_computer";

    public override string Description => "Locks the computer and shows the Windows sign-in screen.";

    protected override Task<string> ExecuteAsync(NoArguments args, ToolContext context, CancellationToken ct) =>
        Task.FromResult(power.Lock() ? "The computer is locked." : "Windows refused to lock the computer.");
}
