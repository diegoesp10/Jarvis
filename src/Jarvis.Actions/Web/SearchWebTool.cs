using System.ComponentModel;
using Jarvis.Actions.Shell;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Web;

internal sealed record SearchWebArguments(
    [Description("What to search for.")] string Query,
    [Description("Where to search: the web, or YouTube for videos.")] SearchSite Site = SearchSite.Web);

internal sealed class SearchWebTool(IShellLauncher shell) : AssistantTool<SearchWebArguments>
{
    public override string Name => "search_web";

    public override string Description => "Searches the internet or YouTube in the default browser.";

    protected override Task<string> ExecuteAsync(SearchWebArguments args, ToolContext context, CancellationToken ct)
    {
        var query = Uri.EscapeDataString(args.Query.Trim());
        var address = args.Site switch
        {
            SearchSite.Youtube => $"https://www.youtube.com/results?search_query={query}",
            _ => $"https://www.google.com/search?q={query}",
        };

        shell.Open(address);
        return Task.FromResult($"Searched for '{args.Query}' on {args.Site}.");
    }
}
