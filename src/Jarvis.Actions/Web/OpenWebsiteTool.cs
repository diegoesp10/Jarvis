using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Web;

internal sealed record OpenWebsiteArguments([Description("Web address or domain, for example youtube.com.")] string Address);

internal sealed class OpenWebsiteTool(IShellLauncher shell) : AssistantTool<OpenWebsiteArguments>
{
    public override string Name => "open_website";

    public override string Description => "Opens a website in the default browser.";

    protected override Task<string> ExecuteAsync(OpenWebsiteArguments args, ToolContext context, CancellationToken ct)
    {
        if (!WebAddress.TryCreate(args.Address, out var address))
            return Task.FromResult($"'{args.Address}' is not a valid web address.");

        shell.Open(address.AbsoluteUri);
        return Task.FromResult($"Opened {address.AbsoluteUri}.");
    }
}
