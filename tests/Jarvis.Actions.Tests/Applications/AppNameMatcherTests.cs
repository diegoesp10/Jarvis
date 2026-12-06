using Jarvis.Actions.Applications;

namespace Jarvis.Actions.Tests.Applications;

public sealed class AppNameMatcherTests
{
    private static readonly string[] InstalledApps =
    [
        "Google Chrome", "Chrome Remote Desktop", "Bloc de notas", "Calculadora", "Spotify", "Uninstall Spotify",
        "Visual Studio 2026", "Visual Studio Code", "Visual Studio Installer", "PowerPoint", "Word", "WordPad",
        "Explorador de archivos", "Configuración", "OBS Studio",
    ];

    [Theory]
    [InlineData("chrome", "Google Chrome")]
    [InlineData("Google Chrome", "Google Chrome")]
    [InlineData("el bloc de notas", "Bloc de notas")]
    [InlineData("calculadora", "Calculadora")]
    [InlineData("configuracion", "Configuración")]
    [InlineData("Spotify", "Spotify")]
    [InlineData("espotify", "Spotify")]
    [InlineData("visual studio", "Visual Studio 2026")]
    [InlineData("visual studio code", "Visual Studio Code")]
    [InlineData("power point", "PowerPoint")]
    [InlineData("word", "Word")]
    [InlineData("OBS", "OBS Studio")]
    [InlineData("el explorador", "Explorador de archivos")]
    public void Finds_the_installed_app_the_user_meant(string query, string expected) =>
        Assert.Equal(expected, AppNameMatcher.FindBest(query, InstalledApps, name => name));

    [Theory]
    [InlineData("el navegador")]
    [InlineData("photoshop")]
    [InlineData("")]
    public void Finds_nothing_when_no_app_matches(string query) =>
        Assert.Null(AppNameMatcher.FindBest(query, InstalledApps, name => name));

    [Fact]
    public void Never_picks_an_uninstaller_by_accident() =>
        Assert.Null(AppNameMatcher.FindBest("spotify", ["Uninstall Spotify"], name => name));
}
