using System.Runtime.InteropServices;
using System.Text;

namespace Jarvis.Hud.Hosting;

internal static partial class LogConsole
{
    public const string SettingKey = "Jarvis:Hud:LogConsole";

    private const string Title = "Jarvis · log";

    public static bool TryOpen()
    {
        if (!AllocConsole())
            return false;

        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = Title;
        return true;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllocConsole();
}
