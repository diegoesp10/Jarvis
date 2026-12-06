using Jarvis.Core.Conversation;

namespace Jarvis.Core.Tests.Conversation;

public sealed class SentenceChunkerTests
{
    [Fact]
    public async Task Regroups_streamed_deltas_into_sentences()
    {
        var sentences = await ChunkAsync("Hola", ", Diego. ¿Abro ", "Chrome? ", "Vale", ".");

        Assert.Equal(["Hola, Diego.", "¿Abro Chrome?", "Vale."], sentences);
    }

    [Fact]
    public async Task Does_not_split_numbers_or_versions()
    {
        var sentences = await ChunkAsync("Uso qwen3.5 y son 3.", "5 grados. Fin");

        Assert.Equal(["Uso qwen3.5 y son 3.5 grados.", "Fin"], sentences);
    }

    [Fact]
    public async Task Splits_on_new_lines_and_ignores_blank_output()
    {
        var sentences = await ChunkAsync("Uno\n\n", "Dos\n", "   ");

        Assert.Equal(["Uno", "Dos"], sentences);
    }

    private static async Task<List<string>> ChunkAsync(params string[] deltas)
    {
        List<string> result = [];
        await foreach (var sentence in SentenceChunker.ChunkAsync(deltas.ToAsyncEnumerable(), TestContext.Current.CancellationToken))
            result.Add(sentence);
        return result;
    }
}
