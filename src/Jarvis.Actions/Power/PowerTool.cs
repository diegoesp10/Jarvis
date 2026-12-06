using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Power;

internal sealed record PowerArguments(
    [Description("Shut down, restart or sleep, or cancel a pending shutdown, restart or sleep.")] PowerAction Action);

internal sealed class PowerTool(IPowerControl power) : AssistantTool<PowerArguments>
{
    public static readonly TimeSpan ShutdownDelay = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan SleepDelay = TimeSpan.FromSeconds(5);

    public const string ShutdownQuestion = "¿Seguro que quieres apagar el ordenador?";
    public const string RestartQuestion = "¿Seguro que quieres reiniciar el ordenador?";

    public override string Name => "power";

    public override string Description =>
        "Shuts down, restarts or puts the computer to sleep, or cancels it. "
        + "The tool itself asks the user to confirm a shutdown or restart, so call it directly.";

    protected override async Task<string> ExecuteAsync(PowerArguments args, ToolContext context, CancellationToken ct) =>
        args.Action switch
        {
            PowerAction.Shutdown => await ConfirmThenAsync(context, ShutdownQuestion, "shut down", power.ShutdownAsync, ct),
            PowerAction.Restart => await ConfirmThenAsync(context, RestartQuestion, "restart", power.RestartAsync, ct),
            PowerAction.Sleep => GoToSleep(),
            PowerAction.Cancel => await power.CancelPendingAsync(ct)
                ? "Cancelled the pending shutdown, restart or sleep."
                : "Nothing was pending, so there was nothing to cancel.",
            _ => throw new ArgumentOutOfRangeException(nameof(args), args.Action, null),
        };

    private string GoToSleep()
    {
        power.Sleep(SleepDelay);
        return $"The computer will go to sleep in {SleepDelay.TotalSeconds:0} seconds.";
    }

    private static async Task<string> ConfirmThenAsync(
        ToolContext context,
        string question,
        string verb,
        Func<TimeSpan, CancellationToken, Task<bool>> action,
        CancellationToken ct)
    {
        if (!await context.Confirmation.ConfirmAsync(question, ct))
            return $"The user did not confirm, so the computer will not {verb}.";

        return await action(ShutdownDelay, ct)
            ? $"The computer will {verb} in {ShutdownDelay.TotalSeconds:0} seconds. The user can still ask to cancel it."
            : $"Windows refused to {verb} the computer.";
    }
}
