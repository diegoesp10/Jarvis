namespace Jarvis.Core.Conversation;

public static class ToneMarker
{
    private static readonly (string Marker, ConversationTone Tone)[] Markers =
    [
        ("🔵", ConversationTone.Neutral),
        ("🟢", ConversationTone.Positive),
        ("✅", ConversationTone.Positive),
        ("🔴", ConversationTone.Alert),
        ("⚠", ConversationTone.Alert),
        ("🚨", ConversationTone.Alert),
    ];

    public static ConversationTone? Find(string text)
    {
        var first = -1;
        ConversationTone? found = null;
        foreach (var (marker, tone) in Markers)
        {
            var index = text.IndexOf(marker, StringComparison.Ordinal);
            if (index >= 0 && (first < 0 || index < first))
            {
                first = index;
                found = tone;
            }
        }

        return found;
    }
}
