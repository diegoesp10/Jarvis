using System.Runtime.InteropServices;
using Jarvis.Actions.Shell;

namespace Jarvis.Actions.Files;

internal sealed partial class WindowsRecycleBin : IRecycleBin
{
    private const uint Delete = 3;
    private const ushort Silent = 0x0004;
    private const ushort NoConfirmation = 0x0010;
    private const ushort AllowUndo = 0x0040;
    private const ushort NoErrorUi = 0x0400;
    private const ushort WantNukeWarning = 0x4000;

    public bool CanRecycle(string path) =>
        Path.GetPathRoot(Path.GetFullPath(path)) is { Length: > 0 } root && new DriveInfo(root).DriveType == DriveType.Fixed;

    public Task<bool> RecycleAsync(string path, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return StaThread.RunAsync(() => Recycle(Path.GetFullPath(path)));
    }

    private static bool Recycle(string path)
    {
        var from = Marshal.StringToHGlobalUni(path + '\0');
        try
        {
            var operation = new FileOperation
            {
                Function = Delete,
                From = from,
                Flags = (ushort)(AllowUndo | NoConfirmation | Silent | NoErrorUi | WantNukeWarning),
            };
            return SHFileOperationW(ref operation) == 0 && operation.AnyOperationsAborted == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(from);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileOperation
    {
        public nint Window;
        public uint Function;
        public nint From;
        public nint To;
        public ushort Flags;
        public int AnyOperationsAborted;
        public nint NameMappings;
        public nint ProgressTitle;
    }

    [LibraryImport("shell32.dll")]
    private static partial int SHFileOperationW(ref FileOperation operation);
}
