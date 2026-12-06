using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class AffirmationTests
{
    [Theory]
    [InlineData("Sí.")]
    [InlineData("Sí, hazlo.")]
    [InlineData("Claro que sí")]
    [InlineData("Vale, adelante.")]
    [InlineData("Por supuesto")]
    [InlineData("De acuerdo")]
    public void Recognizes_a_yes(string answer) => Assert.True(Affirmation.IsYes(answer));

    [Theory]
    [InlineData("No.")]
    [InlineData("No, espera.")]
    [InlineData("Sí... no, mejor no.")]
    [InlineData("Cancela")]
    [InlineData("¿Qué hora es?")]
    [InlineData("")]
    public void Anything_else_is_not_a_yes(string answer) => Assert.False(Affirmation.IsYes(answer));
}
