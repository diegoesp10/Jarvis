using System.Collections.Frozen;

namespace Jarvis.Core.Speech;

public static class StopCommand
{
    private static readonly FrozenSet<string> Phrases = FrozenSet.Create(
        StringComparer.Ordinal,
        "para", "parate", "calla", "callate", "silencio", "basta", "stop", "detente", "dejalo", "suficiente",
        "olvidalo", "esta bien", "no sigas", "corta", "frena", "cancela");

    public static bool IsStop(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var words = CommandWords.Of(text);
        if (words is ["ya"] or ["vale", "ya"] or ["ya", "esta"])
            return true;

        return Phrases.Contains(CommandWords.Essential(words));
    }
}
