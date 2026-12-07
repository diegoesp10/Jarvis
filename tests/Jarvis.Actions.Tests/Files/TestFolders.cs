using Jarvis.Actions.Files;
using Jarvis.Actions.Folders;

namespace Jarvis.Actions.Tests.Files;

internal sealed class TestFolders : IDisposable
{
    public TestFolders()
    {
        Root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"jarvis-tests-{Guid.NewGuid():N}")).FullName;
        Locations = new SystemLocations(
            @"C:\Windows",
            [@"C:\Program Files", @"C:\Program Files (x86)"],
            @"C:\ProgramData",
            @"C:\Users",
            @"C:\Users\Diego",
            [@"C:\Users\Diego\AppData\Roaming", @"C:\Users\Diego\AppData\Local"],
            new Dictionary<PersonalFolder, string>
            {
                [PersonalFolder.Documents] = Folder("Documents"),
                [PersonalFolder.Pictures] = Folder("Pictures"),
                [PersonalFolder.Home] = Root,
            },
            null);
    }

    public string Root { get; }

    public SystemLocations Locations { get; }

    public string Folder(string relative) => Directory.CreateDirectory(Path.Combine(Root, relative)).FullName;

    public string File(string relative, string content = "x")
    {
        var path = Path.Combine(Root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
