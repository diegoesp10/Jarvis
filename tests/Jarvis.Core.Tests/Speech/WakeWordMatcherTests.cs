using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class WakeWordMatcherTests
{
    private readonly WakeWordMatcher matcher = new(["Jarvis"]);

    [Theory]
    [InlineData("Jarvis, ¿qué hora es?", "¿qué hora es?")]
    [InlineData("Oye Jarvis, abre Chrome.", "abre Chrome.")]
    [InlineData("¿Qué hora es, Jarvis?", "¿Qué hora es?")]
    [InlineData("Abre Chrome, Jarvis, por favor.", "Abre Chrome por favor.")]
    [InlineData("Yarvis, sube el volumen.", "sube el volumen.")]
    [InlineData("Harvis apaga la luz", "apaga la luz")]
    [InlineData("Jarbis, ¿qué tal?", "¿qué tal?")]
    [InlineData("Arvis, pon música", "pon música")]
    [InlineData("JARVÍS abre Spotify", "abre Spotify")]
    [InlineData("jaaarvis, kje hora ez?", "kje hora ez?")]
    [InlineData("Carvis, ¿cuánta memoria queda?", "¿cuánta memoria queda?")]
    [InlineData("Carviz sube el volumen", "sube el volumen")]
    [InlineData("Carvish, ¿qué hora es?", "¿qué hora es?")]
    [InlineData("Garvis, abre Spotify", "abre Spotify")]
    [InlineData("Jarvis.", "")]
    [InlineData("Hola, Jarvis.", "")]
    [InlineData("Oje Jarvis", "")]
    public void Finds_the_wake_word_and_returns_the_request_around_it(string transcript, string expected)
    {
        Assert.True(matcher.TryMatch(transcript, out var request));
        Assert.Equal(expected, request);
    }

    [Theory]
    [InlineData("Hola mamá, ¿qué tal?")]
    [InlineData("Harris ganó el partido.")]
    [InlineData("Javier, ven aquí.")]
    [InlineData("Travis Scott")]
    [InlineData("Carlos, ven a cenar.")]
    [InlineData("Marisa, ¿qué tal?")]
    [InlineData("")]
    public void Ignores_speech_without_the_wake_word(string transcript) =>
        Assert.False(matcher.TryMatch(transcript, out _));

    [Theory]
    [InlineData("Hey Jarvis")]
    [InlineData(" ")]
    public void Rejects_wake_words_that_are_not_single_words(string wakeWord) =>
        Assert.Throws<ArgumentException>(() => new WakeWordMatcher([wakeWord]));
}
