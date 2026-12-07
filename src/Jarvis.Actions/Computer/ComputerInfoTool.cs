using System.ComponentModel;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Computer;

internal sealed record ComputerInfoArguments(
    [Description("What to read: summary for an overview, or one part when the user asks about it.")]
    ComputerTopic Topic = ComputerTopic.Summary);

internal sealed class ComputerInfoTool(IComputerInfo computer) : AssistantTool<ComputerInfoArguments>
{
    public override string Name => "get_computer_info";

    public override string Description =>
        "Reads live information about this computer: processor and its load, memory, disks and free space, graphics card, "
        + "network, battery, the programs using the most processor or memory, the Windows version and how long it has been on.";

    protected override async Task<string> ExecuteAsync(ComputerInfoArguments args, ToolContext context, CancellationToken ct) =>
        args.Topic switch
        {
            ComputerTopic.Processor => ComputerReport.Processor(await computer.ReadProcessorAsync(ct)),
            ComputerTopic.Memory => ComputerReport.Memory(computer.ReadMemory()),
            ComputerTopic.Disks => ComputerReport.Disks(computer.ReadDisks()),
            ComputerTopic.Graphics => ComputerReport.Graphics(await computer.ReadGraphicsAsync(ct)),
            ComputerTopic.Network => ComputerReport.Network(computer.ReadNetworks()),
            ComputerTopic.Battery => ComputerReport.Battery(computer.ReadBattery()),
            ComputerTopic.Processes => ComputerReport.Processes(await computer.ReadProcessesAsync(ct)),
            ComputerTopic.System => ComputerReport.System(computer.ReadSystem()),
            _ => await SummarizeAsync(ct),
        };

    private async Task<string> SummarizeAsync(CancellationToken ct)
    {
        var processor = computer.ReadProcessorAsync(ct);
        var graphics = computer.ReadGraphicsAsync(ct);
        string[] parts =
        [
            ComputerReport.System(computer.ReadSystem()),
            ComputerReport.Processor(await processor),
            ComputerReport.Memory(computer.ReadMemory()),
            ComputerReport.Disks(computer.ReadDisks()),
            ComputerReport.Graphics(await graphics),
            ComputerReport.Battery(computer.ReadBattery()),
        ];
        return string.Join(' ', parts);
    }
}
