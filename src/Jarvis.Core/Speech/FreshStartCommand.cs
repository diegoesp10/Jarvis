using System.Collections.Frozen;

namespace Jarvis.Core.Speech;

public static class FreshStartCommand
{
    private static readonly FrozenSet<string> Phrases = FrozenSet.Create(
        StringComparer.Ordinal,
        "empieza de cero", "empecemos de cero", "empezamos de cero", "vamos a empezar de cero",
        "olvida la conversacion", "olvida esta conversacion", "olvida lo que hemos hablado", "olvida todo lo que hemos hablado",
        "nueva conversacion", "borra la conversacion", "reinicia la conversacion");

    public static bool IsFreshStart(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return Phrases.Contains(CommandWords.Essential(CommandWords.Of(text)));
    }
}
