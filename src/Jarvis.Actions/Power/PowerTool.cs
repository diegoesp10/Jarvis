using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Power;

internal sealed record PowerArguments(
    [Description("Shut down, restart or sleep, or cancel a pending shutdown, restart or sleep.")] PowerAction Action);

internal sealed class PowerTool(IPowerControl power, IShutdownRisks risks) : AssistantTool<PowerArguments>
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
            PowerAction.Shutdown => await ConfirmThenAsync(context, PowerAction.Shutdown, power.ShutdownAsync, ct),
            PowerAction.Restart => await ConfirmThenAsync(context, PowerAction.Restart, power.RestartAsync, ct),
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

    private async Task<string> ConfirmThenAsync(
        ToolContext context,
        PowerAction action,
        Func<TimeSpan, CancellationToken, Task<bool>> run,
        CancellationToken ct)
    {
        var verb = action == PowerAction.Shutdown ? "shut down" : "restart";
        var found = await risks.FindAsync(ct);
        if (!await context.Confirmation.ConfirmAsync(Question(action, found), ct))
            return $"The user did not confirm, so the computer will not {verb}.";

        var warned = found.Count > 0 ? $" The user was warned about: {string.Join(", ", found.Select(Explain))}." : string.Empty;
        return await run(ShutdownDelay, ct)
            ? $"The computer will {verb} in {ShutdownDelay.TotalSeconds:0} seconds. The user can still ask to cancel it.{warned}"
            : $"Windows refused to {verb} the computer.";
    }

    private static string Question(PowerAction action, IReadOnlyList<ShutdownRisk> found)
    {
        if (found.Count == 0)
            return action == PowerAction.Shutdown ? ShutdownQuestion : RestartQuestion;

        var verb = action == PowerAction.Shutdown ? "apagarlo" : "reiniciarlo";
        return $"Te recomiendo no {verb} todavía: {Warn(found)}. ¿Quieres {verb} de todos modos?";
    }

    private static string Warn(IReadOnlyList<ShutdownRisk> found)
    {
        List<string> warnings = [];
        var unsaved = found.Where(risk => risk.Kind == ShutdownRiskKind.UnsavedWork).Select(risk => risk.Source).ToList();
        if (unsaved.Count > 0)
            warnings.Add($"{Join(unsaved)} {(unsaved.Count == 1 ? "tiene" : "tienen")} cambios sin guardar");

        var installers = found.Where(risk => risk.Kind == ShutdownRiskKind.Installing).Select(risk => risk.Source).ToList();
        if (installers.Count > 0)
            warnings.Add($"se está instalando algo ({Join(installers)})");

        if (found.Any(risk => risk.Kind == ShutdownRiskKind.UpdatingWindows))
            warnings.Add("Windows está instalando actualizaciones");

        return Join(warnings);
    }

    private static string Join(IReadOnlyList<string> items) =>
        items.Count == 1 ? items[0] : $"{string.Join(", ", items.Take(items.Count - 1))} y {items[^1]}";

    private static string Explain(ShutdownRisk risk) => risk.Kind switch
    {
        ShutdownRiskKind.UnsavedWork => $"{risk.Source} has unsaved changes",
        ShutdownRiskKind.Installing => $"{risk.Source} is installing something",
        _ => "Windows is installing updates",
    };
}
