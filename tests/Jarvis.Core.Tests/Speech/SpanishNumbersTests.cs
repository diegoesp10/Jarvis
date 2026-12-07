using Jarvis.Core.Speech;

namespace Jarvis.Core.Tests.Speech;

public sealed class SpanishNumbersTests
{
    [Theory]
    [InlineData(0, "cero")]
    [InlineData(1, "uno")]
    [InlineData(16, "dieciséis")]
    [InlineData(21, "veintiuno")]
    [InlineData(22, "veintidós")]
    [InlineData(31, "treinta y uno")]
    [InlineData(100, "cien")]
    [InlineData(101, "ciento uno")]
    [InlineData(115, "ciento quince")]
    [InlineData(500, "quinientos")]
    [InlineData(999, "novecientos noventa y nueve")]
    [InlineData(1000, "mil")]
    [InlineData(1024, "mil veinticuatro")]
    [InlineData(2026, "dos mil veintiséis")]
    [InlineData(21000, "veintiún mil")]
    [InlineData(100000, "cien mil")]
    [InlineData(101000, "ciento un mil")]
    [InlineData(1000000, "un millón")]
    [InlineData(2500000, "dos millones quinientos mil")]
    [InlineData(21000000, "veintiún millones")]
    [InlineData(1000000000, "mil millones")]
    [InlineData(-7, "menos siete")]
    public void Cardinal_SpellsTheNumberInSpanish(long number, string expected) =>
        Assert.Equal(expected, SpanishNumbers.Cardinal(number));

    [Theory]
    [InlineData(1, "un")]
    [InlineData(21, "veintiún")]
    [InlineData(31, "treinta y un")]
    [InlineData(101, "ciento un")]
    [InlineData(2, "dos")]
    public void Cardinal_ShortensOneBeforeANoun(long number, string expected) =>
        Assert.Equal(expected, SpanishNumbers.Cardinal(number, beforeNoun: true));

    [Theory]
    [InlineData("Son las 20:31 del lunes.", "Son las veinte y treinta y uno del lunes.")]
    [InlineData("A las 8:00 te aviso.", "A las ocho en punto te aviso.")]
    [InlineData("Es la 1:05.", "Es la una y cinco.")]
    [InlineData("Quedan 12,5 GB libres de 64 GB.", "Quedan doce coma cinco gigas libres de sesenta y cuatro gigas.")]
    [InlineData("Tienes 1 GB libre.", "Tienes un giga libre.")]
    [InlineData("Hay 21 GB en la papelera.", "Hay veintiún gigas en la papelera.")]
    [InlineData("La CPU va al 37 % y la RAM al 81%.", "La CPU va al treinta y siete por ciento y la RAM al ochenta y uno por ciento.")]
    [InlineData("La gráfica está a 54 °C.", "La gráfica está a cincuenta y cuatro grados.")]
    [InlineData("Fuera hace -3 °C.", "Fuera hace menos tres grados.")]
    [InlineData("El procesador va a 3.6 GHz.", "El procesador va a tres coma seis gigahercios.")]
    [InlineData("Ocupa 1.500 MB.", "Ocupa mil quinientos megas.")]
    [InlineData("Cuesta 0,05 €.", "Cuesta cero coma cero cinco euros.")]
    [InlineData("El ping es de 12 ms.", "El ping es de doce milisegundos.")]
    public void Verbalize_SpellsQuantitiesTheVoiceMisreads(string text, string expected) =>
        Assert.Equal(expected, SpanishNumbers.Verbalize(text));

    [Theory]
    [InlineData("Tienes 3 actualizaciones pendientes.")]
    [InlineData("Hoy es 7 de diciembre de 2026.")]
    [InlineData("Instalé la versión 1.7.3 de Chrome.")]
    [InlineData("Tu IP es 192.168.1.10.")]
    [InlineData("Windows 11 Pro 26H2 con COVID-19 en 4K.")]
    [InlineData("Faltan 3 minutos y 5 - 10 segundos.")]
    [InlineData("Una pantalla 16:9.")]
    public void Verbalize_LeavesWhatTheVoiceReadsWell(string text) =>
        Assert.Equal(text, SpanishNumbers.Verbalize(text));
}
