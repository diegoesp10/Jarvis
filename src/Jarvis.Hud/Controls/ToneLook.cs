using System.Windows.Media;
using Jarvis.Core.Conversation;

namespace Jarvis.Hud.Controls;

internal static class ToneLook
{
    public static Color ColorOf(ConversationTone tone) => tone switch
    {
        ConversationTone.Positive => Color.FromRgb(0x2A, 0xF5, 0xA8),
        ConversationTone.Alert => Color.FromRgb(0xFF, 0x3D, 0x57),
        _ => Color.FromRgb(0x12, 0xA8, 0xFF),
    };
}
