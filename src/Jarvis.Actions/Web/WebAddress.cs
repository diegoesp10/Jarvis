using System.Diagnostics.CodeAnalysis;

namespace Jarvis.Actions.Web;

internal static class WebAddress
{
    private const string DefaultTopLevelDomain = ".com";

    public static bool TryCreate(string text, [NotNullWhen(true)] out Uri? address)
    {
        var trimmed = text.Trim().TrimEnd('.');
        var candidate = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : $"https://{trimmed}";
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || uri.Host.Length == 0)
        {
            address = null;
            return false;
        }

        address = uri.Host.Contains('.') || uri.IsLoopback
            ? uri
            : new UriBuilder(uri) { Host = uri.Host + DefaultTopLevelDomain }.Uri;
        return true;
    }
}
