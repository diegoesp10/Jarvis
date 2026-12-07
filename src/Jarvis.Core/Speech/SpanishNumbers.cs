using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Jarvis.Core.Speech;

public static partial class SpanishNumbers
{
    private const long Limit = 1_000_000_000_000;

    private static readonly string[] Units =
    [
        "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve",
        "diez", "once", "doce", "trece", "catorce", "quince", "dieciséis", "diecisiete", "dieciocho", "diecinueve",
        "veinte", "veintiuno", "veintidós", "veintitrés", "veinticuatro", "veinticinco", "veintiséis", "veintisiete", "veintiocho", "veintinueve",
    ];

    private static readonly string[] Tens = ["", "", "", "treinta", "cuarenta", "cincuenta", "sesenta", "setenta", "ochenta", "noventa"];

    private static readonly string[] Hundreds =
        ["", "ciento", "doscientos", "trescientos", "cuatrocientos", "quinientos", "seiscientos", "setecientos", "ochocientos", "novecientos"];

    private static readonly FrozenDictionary<string, SpokenUnit> UnitNames = new Dictionary<string, SpokenUnit>(StringComparer.OrdinalIgnoreCase)
    {
        ["%"] = new("por ciento", "por ciento", Noun: false),
        ["°C"] = new("grado", "grados"),
        ["ºC"] = new("grado", "grados"),
        ["°"] = new("grado", "grados"),
        ["KB"] = new("kilobyte", "kilobytes"),
        ["MB"] = new("mega", "megas"),
        ["GB"] = new("giga", "gigas"),
        ["TB"] = new("tera", "teras"),
        ["Hz"] = new("hercio", "hercios"),
        ["MHz"] = new("megahercio", "megahercios"),
        ["GHz"] = new("gigahercio", "gigahercios"),
        ["Mbps"] = new("megabit por segundo", "megabits por segundo"),
        ["fps"] = new("fotograma por segundo", "fotogramas por segundo"),
        ["ms"] = new("milisegundo", "milisegundos"),
        ["min"] = new("minuto", "minutos"),
        ["W"] = new("vatio", "vatios"),
        ["km/h"] = new("kilómetro por hora", "kilómetros por hora"),
        ["km"] = new("kilómetro", "kilómetros"),
        ["kg"] = new("kilo", "kilos"),
        ["€"] = new("euro", "euros"),
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public static string Verbalize(string text) =>
        Quantity().Replace(Time().Replace(text, SpellTime), SpellQuantity);

    public static string Cardinal(long number, bool beforeNoun = false)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(Math.Abs(number), Limit);

        if (number == 0)
            return Units[0];

        if (number < 0)
            return $"menos {Cardinal(-number, beforeNoun)}";

        var millions = number / 1_000_000;
        var thousands = (int)(number / 1000 % 1000);
        var rest = (int)(number % 1000);

        List<string> words = [];
        if (millions > 0)
            words.Add(millions == 1 ? "un millón" : $"{Cardinal(millions, beforeNoun: true)} millones");

        if (thousands > 0)
            words.Add(thousands == 1 ? "mil" : $"{BelowThousand(thousands, beforeNoun: true)} mil");

        if (rest > 0)
            words.Add(BelowThousand(rest, beforeNoun));

        return string.Join(' ', words);
    }

    private static string SpellTime(Match match)
    {
        var hour = int.Parse(match.Groups["hour"].ValueSpan, CultureInfo.InvariantCulture);
        var minutes = int.Parse(match.Groups["minutes"].ValueSpan, CultureInfo.InvariantCulture);
        var spokenHour = hour switch
        {
            1 => "una",
            21 => "veintiuna",
            _ => Cardinal(hour),
        };

        return minutes == 0 ? $"{spokenHour} en punto" : $"{spokenHour} y {Cardinal(minutes)}";
    }

    private static string SpellQuantity(Match match)
    {
        var digits = match.Groups["number"].Value;
        var fraction = match.Groups["fraction"];
        var unit = match.Groups["unit"];
        var negative = match.Groups["sign"].Success;
        var grouped = digits.Contains('.', StringComparison.Ordinal);

        if (!fraction.Success && !unit.Success && !negative && !grouped)
            return match.Value;

        if (!long.TryParse(digits.Replace(".", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture, out var number) || number >= Limit)
            return match.Value;

        var name = unit.Success ? UnitNames[unit.Value] : null;
        var beforeNoun = name is { Noun: true } && !fraction.Success;

        var spoken = new StringBuilder();
        if (negative)
            spoken.Append("menos ");

        spoken.Append(Cardinal(number, beforeNoun));
        if (fraction.Success)
            spoken.Append(" coma ").Append(SpellFraction(fraction.Value));

        if (name is not null)
            spoken.Append(' ').Append(number == 1 && !fraction.Success ? name.One : name.Many);

        return spoken.ToString();
    }

    private static string SpellFraction(string digits)
    {
        var significant = digits.TrimStart('0');
        var zeros = Enumerable.Repeat(Units[0], digits.Length - significant.Length);
        IEnumerable<string> rest = significant.Length switch
        {
            0 => [],
            <= 3 => [Cardinal(int.Parse(significant, CultureInfo.InvariantCulture))],
            _ => significant.Select(digit => Units[digit - '0']),
        };

        return string.Join(' ', zeros.Concat(rest));
    }

    private static string BelowThousand(int number, bool beforeNoun)
    {
        if (number == 100)
            return "cien";

        var hundreds = number / 100;
        var rest = number % 100;
        if (rest == 0)
            return Hundreds[hundreds];

        var tail = BelowHundred(rest, beforeNoun);
        return hundreds == 0 ? tail : $"{Hundreds[hundreds]} {tail}";
    }

    private static string BelowHundred(int number, bool beforeNoun)
    {
        if (number < 30)
        {
            return (number, beforeNoun) switch
            {
                (1, true) => "un",
                (21, true) => "veintiún",
                _ => Units[number],
            };
        }

        var unit = number % 10;
        if (unit == 0)
            return Tens[number / 10];

        return $"{Tens[number / 10]} y {(unit == 1 && beforeNoun ? "un" : Units[unit])}";
    }

    [GeneratedRegex(@"(?<![\d:])(?<hour>[01]?\d|2[0-3]):(?<minutes>[0-5]\d)(?![\d:])")]
    private static partial Regex Time();

    [GeneratedRegex(@"(?<![\w.,])(?:(?<sign>[-−])(?=\d))?(?<number>\d{1,3}(?:\.\d{3})+|\d+)(?:,(?<fraction>\d+)|\.(?<fraction>\d{1,2}|\d{4,}))?(?![.,]?\d)(?:[   ]?(?<unit>km/h|%|°C|ºC|°|KB|MB|GB|TB|MHz|GHz|Hz|Mbps|fps|ms|min|W|km|kg|€)(?!\w))?(?!\w)", RegexOptions.IgnoreCase)]
    private static partial Regex Quantity();

    private sealed record SpokenUnit(string One, string Many, bool Noun = true);
}
