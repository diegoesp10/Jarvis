using System.Runtime.CompilerServices;
using System.Text;

namespace Jarvis.Core.Conversation;

public static class SentenceChunker
{
    public static async IAsyncEnumerable<string> ChunkAsync(
        IAsyncEnumerable<string> deltas,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var buffer = new StringBuilder();

        await foreach (var delta in deltas.WithCancellation(ct))
        {
            buffer.Append(delta);
            while (TryTakeSentence(buffer, out var sentence))
                yield return sentence;
        }

        var rest = buffer.ToString().Trim();
        if (rest.Length > 0)
            yield return rest;
    }

    private static bool TryTakeSentence(StringBuilder buffer, out string sentence)
    {
        for (var i = 0; i < buffer.Length; i++)
        {
            if (!IsBoundary(buffer, i))
                continue;

            sentence = buffer.ToString(0, i + 1).Trim();
            buffer.Remove(0, i + 1);
            if (sentence.Length > 0)
                return true;

            i = -1;
        }

        sentence = string.Empty;
        return false;
    }

    private static bool IsBoundary(StringBuilder buffer, int index) =>
        buffer[index] == '\n'
        || (buffer[index] is '.' or '!' or '?' or '…' or ';'
            && index + 1 < buffer.Length
            && char.IsWhiteSpace(buffer[index + 1]));
}
