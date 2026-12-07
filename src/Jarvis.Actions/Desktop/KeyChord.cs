using System.Collections.Frozen;
using FlaUI.Core.WindowsAPI;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Desktop;

internal sealed record KeyChord(IReadOnlyList<VirtualKeyShort> Keys)
{
    private static readonly FrozenDictionary<string, VirtualKeyShort> Named = new Dictionary<string, VirtualKeyShort>(StringComparer.Ordinal)
    {
        ["ctrl"] = VirtualKeyShort.CONTROL,
        ["control"] = VirtualKeyShort.CONTROL,
        ["shift"] = VirtualKeyShort.SHIFT,
        ["mayus"] = VirtualKeyShort.SHIFT,
        ["alt"] = VirtualKeyShort.ALT,
        ["win"] = VirtualKeyShort.LWIN,
        ["windows"] = VirtualKeyShort.LWIN,
        ["enter"] = VirtualKeyShort.ENTER,
        ["intro"] = VirtualKeyShort.ENTER,
        ["return"] = VirtualKeyShort.ENTER,
        ["esc"] = VirtualKeyShort.ESCAPE,
        ["escape"] = VirtualKeyShort.ESCAPE,
        ["tab"] = VirtualKeyShort.TAB,
        ["space"] = VirtualKeyShort.SPACE,
        ["espacio"] = VirtualKeyShort.SPACE,
        ["backspace"] = VirtualKeyShort.BACK,
        ["retroceso"] = VirtualKeyShort.BACK,
        ["delete"] = VirtualKeyShort.DELETE,
        ["supr"] = VirtualKeyShort.DELETE,
        ["up"] = VirtualKeyShort.UP,
        ["arriba"] = VirtualKeyShort.UP,
        ["down"] = VirtualKeyShort.DOWN,
        ["abajo"] = VirtualKeyShort.DOWN,
        ["left"] = VirtualKeyShort.LEFT,
        ["izquierda"] = VirtualKeyShort.LEFT,
        ["right"] = VirtualKeyShort.RIGHT,
        ["derecha"] = VirtualKeyShort.RIGHT,
        ["home"] = VirtualKeyShort.HOME,
        ["inicio"] = VirtualKeyShort.HOME,
        ["end"] = VirtualKeyShort.END,
        ["fin"] = VirtualKeyShort.END,
        ["pageup"] = VirtualKeyShort.PRIOR,
        ["page_up"] = VirtualKeyShort.PRIOR,
        ["repag"] = VirtualKeyShort.PRIOR,
        ["pagedown"] = VirtualKeyShort.NEXT,
        ["page_down"] = VirtualKeyShort.NEXT,
        ["avpag"] = VirtualKeyShort.NEXT,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public bool UsesWindowsKey => Keys.Contains(VirtualKeyShort.LWIN);

    public override string ToString() => string.Join('+', Keys);

    public static IReadOnlyList<KeyChord> ParseSequence(string text)
    {
        var chords = TextNormalization.WithoutAccents(text)
            .Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Parse)
            .ToList();
        return chords.Count > 0 ? chords : throw new DesktopException("No keys were given.");
    }

    private static KeyChord Parse(string chord) =>
        new([.. chord.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(KeyOf)]);

    private static VirtualKeyShort KeyOf(string name)
    {
        if (Named.TryGetValue(name, out var key))
            return key;
        if (name.Length == 1 && char.IsAsciiLetter(name[0]))
            return Offset(VirtualKeyShort.KEY_A, name[0] - 'a');
        if (name.Length == 1 && char.IsAsciiDigit(name[0]))
            return Offset(VirtualKeyShort.KEY_0, name[0] - '0');
        if (name.Length is 2 or 3 && name[0] == 'f' && int.TryParse(name.AsSpan(1), out var function) && function is >= 1 and <= 12)
            return Offset(VirtualKeyShort.F1, function - 1);

        throw new DesktopException($"Unknown key '{name}'.");
    }

    private static VirtualKeyShort Offset(VirtualKeyShort first, int offset) => (VirtualKeyShort)((int)first + offset);
}
