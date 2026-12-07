namespace Jarvis.Actions.Computer;

internal static class WindowsEdition
{
    private const int FirstWindows11Build = 22000;

    public static string Normalize(string productName, int build) =>
        build >= FirstWindows11Build ? productName.Replace("Windows 10", "Windows 11", StringComparison.Ordinal) : productName;
}
