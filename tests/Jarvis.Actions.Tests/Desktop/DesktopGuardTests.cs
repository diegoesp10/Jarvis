using Jarvis.Actions.Desktop;
using Jarvis.Actions.Tests.Fakes;

namespace Jarvis.Actions.Tests.Desktop;

public sealed class DesktopGuardTests
{
    [Theory]
    [InlineData("Enviar")]
    [InlineData("Comprar ahora")]
    [InlineData("Eliminar conversación")]
    [InlineData("Realizar pedido")]
    [InlineData("Send")]
    public void Sensitive_buttons_need_confirmation(string name) =>
        Assert.True(DesktopGuard.IsSensitive(new UiElement(1, "button", name, null, UiStates.None)));

    [Theory]
    [InlineData("Inicio")]
    [InlineData("Reproducir")]
    [InlineData("Siguiente canción")]
    [InlineData("Enviado por Ana")]
    public void Everyday_buttons_do_not(string name) =>
        Assert.False(DesktopGuard.IsSensitive(new UiElement(1, "button", name, null, UiStates.None)));

    [Theory]
    [InlineData("Buscar", true)]
    [InlineData("Barra de direcciones y de búsqueda", true)]
    [InlineData("Escribe un mensaje", false)]
    public void Recognizes_search_fields(string name, bool isSearch) =>
        Assert.Equal(isSearch, DesktopGuard.IsSearchField(new UiElement(1, "field", name, null, UiStates.None)));

    [Fact]
    public void Protects_the_apps_diego_listed()
    {
        var guard = TestDesktopOptions.Guard("KeePass");

        Assert.True(guard.IsProtected(TestWindows.Of("KeePassXC", "KeePassXC", "Claves.kdbx - KeePassXC")));
        Assert.False(guard.IsProtected(TestWindows.Of("Spotify", "Spotify", "Spotify Premium")));
    }
}
