using FlaUI.Core.WindowsAPI;
using Jarvis.Actions.Desktop;

namespace Jarvis.Actions.Tests.Desktop;

public sealed class KeyChordTests
{
    [Fact]
    public void Reads_a_shortcut_as_keys_pressed_together()
    {
        var chord = Assert.Single(KeyChord.ParseSequence("Ctrl+Shift+T"));

        Assert.Equal([VirtualKeyShort.CONTROL, VirtualKeyShort.SHIFT, VirtualKeyShort.KEY_T], chord.Keys);
    }

    [Fact]
    public void Reads_several_presses_in_order()
    {
        var chords = KeyChord.ParseSequence("ctrl+l, intro alt+izquierda");

        Assert.Equal(
            [[VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_L], [VirtualKeyShort.ENTER], [VirtualKeyShort.ALT, VirtualKeyShort.LEFT]],
            chords.Select(chord => chord.Keys));
    }

    [Theory]
    [InlineData("f5", VirtualKeyShort.F5)]
    [InlineData("F12", VirtualKeyShort.F12)]
    [InlineData("7", VirtualKeyShort.KEY_7)]
    [InlineData("page_down", VirtualKeyShort.NEXT)]
    [InlineData("Escape", VirtualKeyShort.ESCAPE)]
    [InlineData("espacio", VirtualKeyShort.SPACE)]
    public void Knows_function_digit_and_named_keys(string text, VirtualKeyShort key) =>
        Assert.Equal([key], Assert.Single(KeyChord.ParseSequence(text)).Keys);

    [Theory]
    [InlineData("ctrl+banana")]
    [InlineData("f13")]
    [InlineData("  ")]
    public void Refuses_what_is_not_a_key(string text) => Assert.Throws<DesktopException>(() => KeyChord.ParseSequence(text));
}
