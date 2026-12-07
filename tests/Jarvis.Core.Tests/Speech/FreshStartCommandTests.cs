using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class FreshStartCommandTests
{
    [Theory]
    [InlineData("Empieza de cero")]
    [InlineData("Jarvis, empieza de cero, por favor.")]
    [InlineData("Olvida lo que hemos hablado")]
    [InlineData("Vale, nueva conversación.")]
    [InlineData("Oye, borra la conversación")]
    public void Recognizes_a_request_to_start_afresh(string text) => Assert.True(FreshStartCommand.IsFreshStart(text));

    [Theory]
    [InlineData("Empieza de cero la canción")]
    [InlineData("Busca el archivo nueva conversación")]
    [InlineData("Olvídalo")]
    [InlineData("¿Qué hora es?")]
    [InlineData("")]
    public void Ignores_anything_else(string text) => Assert.False(FreshStartCommand.IsFreshStart(text));
}
