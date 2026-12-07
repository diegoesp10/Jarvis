using Jarvis.Actions.Updates;

namespace Jarvis.Actions.Tests.Updates;

public sealed class WingetTableTests
{
    private const string Output = """
           -{CR}   |{CR}Nombre                                                       Id                                 Versión             Disponible          Origen
        ----------------------------------------------------------------------------------------------------------------------------------------------
        AnyDesk                                                      AnyDesk.AnyDesk                    ad 9.6.7            9.8.5               winget
        Microsoft Visual C++ 2013 Redistributable (x86) - 12.0.30501 Microsoft.VCRedist.2013.x86        12.0.30501.0        12.0.40664.0        winget
        Python Launcher                                              Python.Launcher                    < 3.15.2            3.15.2              winget
        Subsistema de Windows para Linux                             Microsoft.WSL                      2.7.14.0            3.0.5               winget
        4 actualizaciones disponibles.
        1 paquetes tienen anclajes que impiden la actualización.

        """;

    [Fact]
    public void Reads_every_row_of_the_update_table()
    {
        var updates = WingetTable.Parse(Output.Replace("{CR}", "\r", StringComparison.Ordinal));

        Assert.Equal(
            [
                new PackageUpdate("AnyDesk", "AnyDesk.AnyDesk", "ad 9.6.7", "9.8.5"),
                new PackageUpdate("Microsoft Visual C++ 2013 Redistributable (x86) - 12.0.30501", "Microsoft.VCRedist.2013.x86", "12.0.30501.0", "12.0.40664.0"),
                new PackageUpdate("Python Launcher", "Python.Launcher", "< 3.15.2", "3.15.2"),
                new PackageUpdate("Subsistema de Windows para Linux", "Microsoft.WSL", "2.7.14.0", "3.0.5"),
            ],
            updates);
    }

    [Theory]
    [InlineData("")]
    [InlineData("No se encontró ninguna actualización disponible.")]
    public void Finds_nothing_when_there_is_no_table(string output) => Assert.Empty(WingetTable.Parse(output));
}
