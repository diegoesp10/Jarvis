using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class StopCommandTests
{
    [Theory]
    [InlineData("Para.")]
    [InlineData("Jarvis, para.")]
    [InlineData("¡Cállate ya!")]
    [InlineData("Silencio, por favor.")]
    [InlineData("Vale, ya.")]
    [InlineData("Ya está.")]
    [InlineData("Basta ya")]
    [InlineData("Déjalo.")]
    [InlineData("Stop")]
    public void Recognizes_a_request_to_stop_talking(string text) => Assert.True(StopCommand.IsStop(text));

    [Theory]
    [InlineData("Para la música.")]
    [InlineData("Cancela el apagado.")]
    [InlineData("Ya que estás, abre Chrome.")]
    [InlineData("Vale")]
    [InlineData("")]
    public void Anything_else_is_not_a_stop(string text) => Assert.False(StopCommand.IsStop(text));
}
