using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class SpokenTextTests
{
    [Theory]
    [InlineData("Son las diez y cuarto.", "Son las diez y cuarto.")]
    [InlineData("**Crea un ritual** antes de dormir.", "Crea un ritual antes de dormir.")]
    [InlineData("### Consejos", "Consejos")]
    [InlineData("- Evita las pantallas.", "Evita las pantallas.")]
    [InlineData("2) Cena ligero.", "Cena ligero.")]
    [InlineData("¡Hecho! 🎉👍🏻", "¡Hecho!")]
    [InlineData("Abro   Chrome\n ahora.", "Abro Chrome ahora.")]
    [InlineData("Faltan 19 días.", "Faltan 19 días.")]
    [InlineData("Entre 18 y 20 °C, unos 5 € al mes ✅", "Entre 18 y 20 °C, unos 5 € al mes")]
    [InlineData("</think> ¡He subido el volumen!", "¡He subido el volumen!")]
    public void Clean_KeepsOnlySpeakableText(string text, string expected) =>
        Assert.Equal(expected, SpokenText.Clean(text));

    [Theory]
    [InlineData("1.")]
    [InlineData("  ")]
    [InlineData("**")]
    [InlineData("🙂")]
    public void Clean_ReturnsEmpty_WhenNothingCanBeSpoken(string text) =>
        Assert.Empty(SpokenText.Clean(text));
}
