using Jarvis.Core.Tools;

namespace Jarvis.Evaluation.Reporting;

internal sealed record ToolCatalog(int Tools, int DescriptionCharacters, int SchemaCharacters)
{
    private const int CharactersPerToken = 4;

    public int ApproximateTokens => (DescriptionCharacters + SchemaCharacters) / CharactersPerToken;

    public static ToolCatalog Measure(IEnumerable<IAssistantTool> tools)
    {
        var catalog = tools.ToList();
        return new ToolCatalog(
            catalog.Count,
            catalog.Sum(tool => tool.Name.Length + tool.Description.Length),
            catalog.Sum(tool => tool.ParametersSchema.GetRawText().Length));
    }
}
