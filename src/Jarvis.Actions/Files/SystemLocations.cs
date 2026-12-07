using System.Runtime.InteropServices;
using Jarvis.Actions.Folders;

namespace Jarvis.Actions.Files;

internal sealed partial record SystemLocations(
    string Windows,
    IReadOnlyList<string> ProgramFiles,
    string ProgramData,
    string Users,
    string Profile,
    IReadOnlyList<string> AppData,
    IReadOnlyDictionary<PersonalFolder, string> Personal,
    string? OneDrive)
{
    private static readonly Guid DownloadsFolder = new("374DE290-123F-4565-9164-39C4925E467B");

    public IEnumerable<string> MainFolders =>
        [Users, Profile, ProgramData, .. ProgramFiles, .. AppData, .. Personal.Values, .. OneDrive is null ? [] : new[] { OneDrive }];

    public static SystemLocations Current()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new SystemLocations(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            [.. new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
                .Select(Environment.GetFolderPath)
                .Where(path => path.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)],
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            Path.GetDirectoryName(profile) ?? profile,
            profile,
            [Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)],
            new Dictionary<PersonalFolder, string>
            {
                [PersonalFolder.Desktop] = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                [PersonalFolder.Documents] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                [PersonalFolder.Downloads] = DownloadsPath() ?? Path.Combine(profile, "Downloads"),
                [PersonalFolder.Pictures] = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                [PersonalFolder.Music] = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                [PersonalFolder.Videos] = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                [PersonalFolder.Home] = profile,
            },
            Environment.GetEnvironmentVariable("OneDrive") is { Length: > 0 } oneDrive && Directory.Exists(oneDrive) ? oneDrive : null);
    }

    public IReadOnlyList<string> SearchRoots(PersonalFolder? folder)
    {
        if (folder is { } chosen && chosen != PersonalFolder.ThisPc && Personal.TryGetValue(chosen, out var single))
            return [single];

        var roots = Personal.Where(pair => pair.Key != PersonalFolder.Home).Select(pair => pair.Value);
        if (OneDrive is not null)
            roots = roots.Append(OneDrive);

        var distinct = roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return [.. distinct.Where(root => !distinct.Any(other => other != root && PathRules.IsWithin(root, other)))];
    }

    private static string? DownloadsPath()
    {
        if (SHGetKnownFolderPath(DownloadsFolder, 0, 0, out var path) != 0)
            return null;

        try
        {
            return Marshal.PtrToStringUni(path);
        }
        finally
        {
            Marshal.FreeCoTaskMem(path);
        }
    }

    [LibraryImport("shell32.dll")]
    private static partial int SHGetKnownFolderPath(in Guid folderId, uint flags, nint token, out nint path);
}
