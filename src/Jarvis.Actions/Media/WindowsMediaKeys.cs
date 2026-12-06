using System.Runtime.InteropServices;

namespace Jarvis.Actions.Media;

internal sealed partial class WindowsMediaKeys : IMediaKeys
{
    private const uint ExtendedKey = 0x1;
    private const uint KeyUp = 0x2;

    public void Press(MediaAction action)
    {
        var key = VirtualKeyOf(action);
        keybd_event(key, 0, ExtendedKey, 0);
        keybd_event(key, 0, ExtendedKey | KeyUp, 0);
    }

    private static byte VirtualKeyOf(MediaAction action) => action switch
    {
        MediaAction.Next => 0xB0,
        MediaAction.Previous => 0xB1,
        MediaAction.Stop => 0xB2,
        MediaAction.PlayPause => 0xB3,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
    };

    [LibraryImport("user32.dll")]
    private static partial void keybd_event(byte virtualKey, byte scanCode, uint flags, nuint extraInfo);
}
