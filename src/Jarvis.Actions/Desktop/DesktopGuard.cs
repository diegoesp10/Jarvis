using System.Collections.Frozen;
using System.Text.RegularExpressions;
using Jarvis.Actions.Applications;
using Jarvis.Core.Speech;
using Microsoft.Extensions.Options;

namespace Jarvis.Actions.Desktop;

internal sealed partial class DesktopGuard(IOptions<DesktopOptions> options)
{
    private static readonly FrozenSet<string> SensitiveWords = FrozenSet.Create(
        StringComparer.Ordinal,
        "enviar", "envia", "comprar", "compra", "pagar", "paga", "pago", "eliminar", "elimina", "borrar", "borra",
        "publicar", "publica", "transferir", "transferencia", "confirmar", "confirma", "aceptar", "suscribirse",
        "suscribir", "desinstalar", "vaciar", "formatear", "tramitar", "realizar", "firmar",
        "send", "buy", "purchase", "pay", "checkout", "order", "delete", "remove", "publish", "post", "transfer",
        "confirm", "accept", "subscribe", "uninstall", "empty", "format", "sign");

    private static readonly FrozenSet<string> SearchWords = FrozenSet.Create(
        StringComparer.Ordinal,
        "buscar", "busca", "buscador", "busqueda", "search", "find", "direccion", "direcciones", "address", "url",
        "filtrar", "filtro", "filter");

    public bool IsProtected(DesktopWindow window) =>
        options.Value.ProtectedApps.Any(app => window.Names.Any(name => AppNameMatcher.Score(app, name) is not null));

    public static string ProtectedMessage(DesktopWindow window) =>
        $"Diego has protected {window.App}, so Jarvis does not read or control it.";

    public static bool IsSensitive(UiElement element) => WordsOf(element).Any(SensitiveWords.Contains);

    public static bool IsSearchField(UiElement? element) => element is not null && WordsOf(element).Any(SearchWords.Contains);

    private static string[] WordsOf(UiElement element) => Words().Split(TextNormalization.WithoutAccents(element.Name));

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex Words();
}
