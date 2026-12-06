using Jarvis.Core.Conversation;
using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Conversation;

public sealed class ToneMarkerTests
{
    [Theory]
    [InlineData("🟢 ¡Genial, me alegro!", ConversationTone.Positive)]
    [InlineData("🔴 Eso es peligroso.", ConversationTone.Alert)]
    [InlineData("⚠️ Cuidado con eso.", ConversationTone.Alert)]
    [InlineData("🔵 Son las diez.", ConversationTone.Neutral)]
    [InlineData("🔴 No me gusta. 🟢 Pero lo hago.", ConversationTone.Alert)]
    public void Finds_the_first_tone_marker(string text, ConversationTone expected) =>
        Assert.Equal(expected, ToneMarker.Find(text));

    [Fact]
    public void Text_without_a_marker_has_no_tone() => Assert.Null(ToneMarker.Find("Son las diez."));

    [Theory]
    [InlineData("🟢 ¡Genial, me alegro!", "¡Genial, me alegro!")]
    [InlineData("🔴 Eso es peligroso.", "Eso es peligroso.")]
    [InlineData("⚠️ Cuidado con eso.", "Cuidado con eso.")]
    public void Markers_are_never_spoken(string text, string spoken) => Assert.Equal(spoken, SpokenText.Clean(text));
}
